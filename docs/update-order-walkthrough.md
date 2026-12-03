# Walkthrough: Update an order, and which logic goes in which layer

This page follows one operation, **`PUT /api/orders/{id}`** (replace the items of an order), through the whole solution. It has rules in **every** layer, so it shows *why* each piece of logic lives where it does.

## The requirement

> A customer can change the items of an order they placed, with these conditions:
>
> 1. The request must be well-formed: version given, 1–20 items, each with a name, quantity > 0 and price > 0.
> 2. The order must exist.
> 3. The customer must be editing the latest version. If someone else changed it meanwhile, reject the change.
> 4. Only **placed** orders can change. Draft or cancelled orders cannot.
> 5. Changes are allowed only within **24 hours** of placing the order.
> 6. The order must keep at least one item (to remove everything, cancel instead).
> 7. The same product cannot appear twice (ignoring case and spaces).
> 8. All items use the order's currency.
> 9. The new total must not exceed **10,000**.
> 10. The update is **all-or-nothing**: if any rule fails, nothing changes.
> 11. If two people save at the same moment, only one wins.
> 12. Email the customer if the total changed.

## Where each rule lives

| # | Rule | Layer | File | HTTP if broken |
|---|---|---|---|---|
| 1 | Request is well-formed | **Application** (validator) | [UpdateOrderCommandValidator.cs](../src/CleanArch.Application/Orders/Commands/UpdateOrder/UpdateOrderCommandValidator.cs) | 400 |
| 2 | Order exists | **Application** (handler) | [UpdateOrderCommandHandler.cs](../src/CleanArch.Application/Orders/Commands/UpdateOrder/UpdateOrderCommandHandler.cs) | 404 |
| 3 | Client has the latest version | **Application** (handler) | same | 409 |
| 4–9 | Status, edit window, ≥1 item, no duplicates, currency, total limit | **Domain** | [Order.cs](../src/CleanArch.Domain/Entities/Order.cs) → `UpdateItems` | 422 |
| 10 | All-or-nothing in memory | **Domain** | `UpdateItems` checks everything before changing anything | 422 |
| 10 | All-or-nothing in the database | **Persistence** | one `SaveChanges` = one transaction | — |
| 11 | Two simultaneous saves | **Persistence** | [OrderConfiguration.cs](../src/CleanArch.Persistence/Configurations/OrderConfiguration.cs) (`IsConcurrencyToken`), [UnitOfWork.cs](../src/CleanArch.Persistence/UnitOfWork.cs) | 409 |
| 12 | Email if total changed | **Application** (handler) decides; **Infrastructure** sends | handler + [LoggingEmailService.cs](../src/CleanArch.Infrastructure/Services/LoggingEmailService.cs) | — |
| — | URL id + body → command; result → 200 | **Presentation** | [OrdersController.cs](../src/CleanArch.Api/Controllers/OrdersController.cs) `Update` | — |
| — | Exception → status code | **Presentation** | [GlobalExceptionHandler.cs](../src/CleanArch.Api/Middleware/GlobalExceptionHandler.cs) | 400/404/409/422 |

## Why each rule is where it is

### Presentation: only HTTP work

The controller takes the id from the URL and the version and items from the body, builds an `UpdateOrderCommand`, and returns `200 OK` with the updated order. **It checks no rules at all.**

*Why:* if the edit-window rule lived in the controller, a second entry point (a background job, a gRPC service, a console admin tool) would have to copy it, and the copies would drift apart. Presentation should only translate between HTTP and the use case.

### Application validator: the shape of the request (rule 1)

"Quantity must be > 0" and "at most 20 lines" can be checked **by looking at the request alone**. The validator runs **before** the database is touched, and it reports **every** problem at once, by field name, as a 400.

*Why not Domain?* The Domain also refuses a quantity of 0, as a safety net. But the Domain stops at the first broken rule and knows nothing about request field names like `Items[2].Quantity`. The validator gives callers friendly, complete feedback; the Domain guarantees correctness.

*Why not Presentation?* The same command could come from somewhere other than HTTP, and it still needs validating.

### Application handler: orchestration (rules 2, 3, 12)

The handler decides the **order of steps**: validate → load → version check → ask the Domain → save → notify. It talks to the database, clock and email **only through interfaces**.

- **"Does the order exist?" (2)** is a question about *this use case*, not about orders. An `Order` object cannot check whether it exists itself.
- **"Is the client's version current?" (3)** is about the *request* (did the caller see stale data?). It is not a business rule about orders, so it stays out of the Domain. Checking here gives a fast, clear 409 before any work is done.
- **"Email if the total changed" (12)** is a *notification policy* for this use case. Another use case (say, an admin bulk-repricing tool) might choose not to email. The *decision* is in Application; the *sending* is in Infrastructure, behind `IEmailService`.
- **The current time** comes from `IDateTimeProvider`, and the handler passes it into the Domain. The Domain never reads the clock itself.

### Domain: the business rules (rules 4–10)

Status, edit window, minimum one item, no duplicates, single currency and the 10,000 limit are **facts about what a valid order is**. They are true no matter who changes the order, or how. So they live inside `Order.UpdateItems`, next to the data they protect.

*Why this matters:*
- **They can't be bypassed.** `Order` has private setters and a private item list, so there is no way to change items except through its methods.
- **They're shared.** `AddItem` (used by Create) and `UpdateItems` use the same private `CreateValidItem` and `EnsureWithinTotalLimit` helpers, so Create and Update can never disagree about what a valid item is.
- **All-or-nothing (10).** `UpdateItems` builds and checks the whole new item list first, and replaces `_items` only if every rule passes. A failed update leaves the object exactly as it was (see the `Failed_update_leaves_the_order_unchanged` test).
- **Easy to test.** The time is a parameter (`nowUtc`), so the 24-hour rule can be tested at exactly 24h and 24h + 1s with no mocks. See [OrderUpdateItemsTests.cs](../tests/CleanArch.Application.Tests/Domain/OrderUpdateItemsTests.cs).

The Domain also bumps `Version` and sets `LastModifiedAtUtc`. Both record the fact that the order changed, so they change together with the order.

### Persistence: guarantees only the database can give (rules 10, 11)

The version check in the handler (rule 3) has a gap. If requests A and B both load version 1 at the same moment, **both pass the check**. Only the database can settle who wins, atomically:

- `builder.Property(o => o.Version).IsConcurrencyToken()` makes EF Core add `WHERE Version = 1` to the `UPDATE`. The first save matches and writes version 2. The second save matches no row, and EF throws `DbUpdateConcurrencyException`.
- `UnitOfWork` catches that **EF-specific** exception and rethrows it as the Application's own `ConcurrencyConflictException`. *Why:* otherwise Application and Presentation would have to reference EF Core to handle it, which is exactly the dependency Clean Architecture forbids.
- One `SaveChanges` runs in **one transaction**, so the order row and its item rows are saved together or not at all.

> **Lesson learned while building this sample:** it first used EF Core's *in-memory* provider, which has **no transactions**. In a race test, the losing request was correctly rejected, **but its new item row had already been written**, so the order ended up with items from both requests. Switching to SQLite (which has real transactions) fixed it, and only `Persistence` had to change. The all-or-nothing guarantee in the database is a Persistence responsibility, and it depends on the database you choose.

### Infrastructure: how the email is sent

`LoggingEmailService` implements `IEmailService`. Replacing it with SMTP or SendGrid changes nothing in the rules above.

## The flow

```mermaid
sequenceDiagram
    autonumber
    actor Client
    box Presentation
        participant Ctrl as OrdersController
        participant EH as GlobalExceptionHandler
    end
    box Application
        participant H as UpdateOrderCommandHandler
        participant V as UpdateOrderCommandValidator
    end
    box Domain
        participant O as Order
    end
    box Persistence
        participant Repo as OrderRepository
        participant UoW as UnitOfWork
    end
    box Infrastructure
        participant Clk as SystemDateTimeProvider
        participant Mail as LoggingEmailService
    end

    Client->>Ctrl: PUT /api/orders/{id} { version, items }
    Ctrl->>H: Handle(UpdateOrderCommand)
    H->>V: ValidateAndThrow
    Note right of V: rule 1 → ValidationException → 400
    H->>Repo: GetByIdAsync(id)
    Note right of H: rule 2 → NotFoundException → 404
    Note right of H: rule 3: version ≠ expected → ConcurrencyConflictException → 409
    H->>Clk: UtcNow
    H->>O: UpdateItems(lines, now)
    Note over O: rules 4–10 → DomainException → 422<br/>on success: items replaced, Version++
    H->>UoW: SaveChangesAsync()
    Note right of UoW: rule 11: UPDATE … WHERE Version = old<br/>no row → 409 (one transaction)
    H->>Mail: SendAsync (only if total changed)
    H-->>Ctrl: OrderDto (new version)
    Ctrl-->>Client: 200 OK
    Note over EH,Client: Any exception above bubbles up to GlobalExceptionHandler,<br/>which returns the matching status code.
```

## A quick guide for placing new logic

Ask these questions in order:

1. **Is it about HTTP** (routes, headers, status codes, JSON shape)? → **Presentation**
2. **Can it be checked from the request alone,** without loading anything? → **Application validator**
3. **Would the rule still hold if the change came from a different screen, API or job?** → **Domain**
4. **Does it coordinate steps, call outside services, or apply a policy for this one use case?** → **Application handler**
5. **Does it depend on how or where data is stored** (transactions, locking, SQL, EF types)? → **Persistence**
6. **Does it talk to the outside world** (email, files, third-party APIs, the clock)? → **Infrastructure**, behind an interface defined in Application

**Warning signs** that logic is in the wrong place:
- A controller has an `if` about business state → move it to the Domain.
- A handler changes an entity's fields directly → there should be a method on the entity.
- A Domain class calls `DateTime.UtcNow`, a repository, or a logger → pass the value in instead.
- Application or Presentation code catches `DbUpdateException` → Persistence should translate it.

## Try it

- Tests: `dotnet test`. The rules are covered by [OrderUpdateItemsTests.cs](../tests/CleanArch.Application.Tests/Domain/OrderUpdateItemsTests.cs) (Domain) and [UpdateOrderCommandHandlerTests.cs](../tests/CleanArch.Application.Tests/Orders/UpdateOrderCommandHandlerTests.cs) (Application).
- HTTP: run the API and use the "Update" requests in [CleanArch.Api.http](../src/CleanArch.Api/CleanArch.Api.http). They return 200, 409, 422, 422 and 400 in order.
