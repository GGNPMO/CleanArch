# Clean Architecture

This project uses **Clean Architecture**. The code is split into layers, and each layer has one job. Dependencies point **inward**, toward the core (**Domain** and **Application**). The core does not depend on databases, frameworks, the UI or outside services.

```
                 ┌──────────────┐
                 │ Presentation │
                 └──────┬───────┘
                        │
                        ▼
                 ┌──────────────┐
        ┌──────▶ │ Application  │ ◀──────┐
        │        └──────┬───────┘        │
        │               │                │
        │               ▼                │
        │        ┌──────────────┐        │
        │   ┌──▶ │    Domain    │        │
        │   │    └──────────────┘        │
        │   │                            │
 ┌──────┴───┴──┐                ┌────────┴───────┐
 │ Persistence │                │ Infrastructure │
 └─────────────┘                └────────────────┘
```

An arrow means "depends on / references". For example, `Presentation → Application` means the Presentation project references the Application project.

---

## Layers

### 1. Domain (the core)

The center of the system. It holds the business concepts and rules, and it **depends on nothing**.

**Contains:**
- **Entities**: core business objects with identity (e.g. `Customer`, `Order`)
- **Value Objects**: immutable types defined by their values (e.g. `Money`, `Address`)
- **Enums and constants** used by the business
- **Domain events** (e.g. `OrderPlaced`)
- **Domain exceptions** and business rule checks
- **Base types** (e.g. `BaseEntity`, `AuditableEntity`)

**Rules:**
- No references to other projects.
- No framework, ORM or UI code. Plain classes only.

---

### 2. Application (use cases)

Defines **what the system does**. It coordinates domain objects to carry out use cases, and it declares the **interfaces (abstractions)** that the outer layers implement.

**Contains:**
- **Use cases / features**: commands and queries (e.g. `CreateOrderCommand`, `GetOrderByIdQuery`) and their handlers
- **Interfaces (contracts)** for outside concerns, such as `IOrderRepository`, `IUnitOfWork`, `IEmailService`, `IDateTimeProvider`
- **DTOs / view models** passed in and out of use cases
- **Validation** (e.g. FluentValidation validators)
- **Mapping** between entities and DTOs (e.g. AutoMapper profiles)
- **Cross-cutting behaviours** (logging, validation pipelines, application exceptions)

**Rules:**
- Depends **only on Domain**.
- Knows *that* data is saved or an email is sent, but not *how*. It works through interfaces only.

---

### 3. Persistence (data access)

Implements **how data is stored and retrieved**. It provides the data-access interfaces defined in Application.

**Contains:**
- **DbContext** (e.g. Entity Framework Core `ApplicationDbContext`)
- **Repository implementations** (e.g. `OrderRepository : IOrderRepository`)
- **Unit of Work** implementation
- **Entity configurations** (Fluent API mappings, table/column setup)
- **Migrations** and seed data
- **Registration** of persistence services (e.g. `AddPersistenceServices()`)

**Dependencies:**
- **Application**: to implement its interfaces (`IOrderRepository`, etc.)
- **Domain**: to map and persist the entities

---

### 4. Infrastructure (external services)

Implements the **non-database outside concerns** that Application needs. Like Persistence, it implements interfaces defined in Application.

**Contains:**
- **Email / SMS / notification** services (e.g. `EmailService : IEmailService`)
- **File storage** (local disk, Azure Blob, AWS S3)
- **Third-party API clients** (payment gateways, external REST APIs)
- **Identity / authentication** helpers, token generation
- **Logging, caching, message queues**, date/time providers
- **Registration** of infrastructure services (e.g. `AddInfrastructureServices()`)

**Dependencies:**
- **Application**: to implement its interfaces

---

### 5. Presentation (entry point / UI)

The outermost layer and the **entry point** for users or clients. It takes requests, passes them to Application, and returns responses.

**Contains:**
- **Web API controllers / minimal API endpoints**, MVC/Razor pages, or a Blazor/SPA front end
- **Request/response models** for the transport layer
- **Middleware** (global exception handling, authentication, CORS)
- **Startup / `Program.cs`**: sets up dependency injection by calling the Application, Persistence and Infrastructure registration methods
- **Configuration** (`appsettings.json`)

**Dependencies:**
- **Application**: to send commands and queries
- (Composition root only) references Persistence and Infrastructure to **register** their services. Controllers never call them directly.

---

## Dependency summary

| Layer          | Depends on              | Implements interfaces from | Purpose                          |
|----------------|-------------------------|----------------------------|----------------------------------|
| Domain         | — (nothing)             | —                          | Business entities and rules      |
| Application    | Domain                  | —                          | Use cases and abstractions       |
| Persistence    | Application, Domain     | Application                | Database / data access           |
| Infrastructure | Application             | Application                | External services (email, files) |
| Presentation   | Application             | —                          | API / UI entry point             |

## Why this structure?

- **Independent of frameworks**: the business logic does not depend on EF Core, ASP.NET or any other library.
- **Testable**: Domain and Application can be unit-tested without a database or web server, because outside concerns sit behind interfaces you can mock.
- **Swappable details**: you can replace SQL Server with PostgreSQL, or SMTP with SendGrid, by changing only Persistence or Infrastructure.
- **Clear boundaries**: each layer has one responsibility, so it's obvious where new code belongs.

## Architecture diagrams

> These diagrams use [Mermaid](https://mermaid.js.org/). GitHub renders them automatically. In VS Code, install the *Markdown Preview Mermaid Support* extension and open the Markdown preview (`Ctrl+Shift+V`).

### 1. Components and how they connect

Solid arrows show **calls at runtime**. Dashed arrows show **"implements"**: a class in an outer layer provides an interface that the Application layer defines.

```mermaid
flowchart TB
    Client(["HTTP client<br/>browser · Postman · .http file"])

    subgraph PRES["Presentation · CleanArch.Api"]
        direction TB
        EH["GlobalExceptionHandler<br/>exception → HTTP status"]
        CTRL["OrdersController<br/>+ CreateOrderRequest"]
        PROG["Program.cs<br/>composition root (DI wiring)"]
    end

    subgraph APP["Application"]
        direction TB
        HND["Command / Query handlers<br/>CreateOrder · CancelOrder<br/>GetOrderById · GetOrders"]
        VAL["CreateOrderCommandValidator"]
        DTO["OrderDto"]
        IFACE[["Interfaces<br/>IOrderRepository · IUnitOfWork<br/>IEmailService · IDateTimeProvider"]]
    end

    subgraph DOM["Domain"]
        direction TB
        ORD["Order · OrderItem<br/>(entities + business rules)"]
        MON["Money<br/>(value object)"]
    end

    subgraph PERS["Persistence"]
        direction TB
        REPO["OrderRepository"]
        UOW["UnitOfWork"]
        DB[("AppDbContext<br/>EF Core · SQLite")]
    end

    subgraph INFRA["Infrastructure"]
        direction TB
        MAIL["LoggingEmailService"]
        CLOCK["SystemDateTimeProvider"]
    end

    Client -- "1 HTTP request (JSON)" --> CTRL
    CTRL -- "2 command / query" --> HND
    HND -- "3 validate input" --> VAL
    HND -- "4 create / change" --> ORD
    ORD --- MON
    HND -- "5 save · read · notify<br/>(through interfaces only)" --> IFACE
    HND -- "6 map result" --> DTO
    CTRL -- "7 HTTP response" --> Client
    EH -. "catches errors from any layer" .-> CTRL

    REPO -. implements .-> IFACE
    UOW -. implements .-> IFACE
    MAIL -. implements .-> IFACE
    CLOCK -. implements .-> IFACE
    REPO --> DB
    UOW --> DB

    PROG -. "registers services of" .-> APP
    PROG -. "registers services of" .-> PERS
    PROG -. "registers services of" .-> INFRA
```

**Key idea (Dependency Inversion):** at runtime the call goes *outward*: the handler ends up running `OrderRepository` and `LoggingEmailService`. In the source code, though, the dependency points *inward*: the handler only knows about `IOrderRepository` and `IEmailService`. `Program.cs` connects each interface to its implementation when the app starts.

```mermaid
flowchart LR
    subgraph "Runtime call direction"
        direction LR
        A1["CreateOrderCommandHandler"] -->|calls| B1["OrderRepository"]
    end
    subgraph "Source-code dependency direction"
        direction LR
        B2["OrderRepository<br/>(Persistence)"] -->|implements| A2["IOrderRepository<br/>(Application)"]
        A3["CreateOrderCommandHandler<br/>(Application)"] -->|uses| A2
    end
```

### 2. Request flow: create an order (`POST /api/orders`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    box Presentation
        participant Ctrl as OrdersController
    end
    box Application
        participant H as CreateOrderCommandHandler
        participant V as CreateOrderCommandValidator
    end
    box Domain
        participant O as Order
    end
    box Infrastructure
        participant Clk as IDateTimeProvider<br/>→ SystemDateTimeProvider
        participant Mail as IEmailService<br/>→ LoggingEmailService
    end
    box Persistence
        participant Repo as IOrderRepository<br/>→ OrderRepository
        participant UoW as IUnitOfWork<br/>→ UnitOfWork
        participant DB as AppDbContext
    end

    Client->>Ctrl: POST /api/orders (CreateOrderRequest JSON)
    Ctrl->>Ctrl: map request → CreateOrderCommand
    Ctrl->>H: Handle(command)
    H->>V: ValidateAndThrow(command)
    V-->>H: ok (otherwise ValidationException → 400)
    H->>Clk: UtcNow
    Clk-->>H: current time
    H->>O: Order.Create(email, currency, now)
    H->>O: AddItem(...) for each item
    H->>O: Place()
    Note over O: Business rules are checked here<br/>(otherwise DomainException → 422)
    H->>Repo: AddAsync(order)
    Repo->>DB: Orders.Add(order)
    H->>UoW: SaveChangesAsync()
    UoW->>DB: SaveChangesAsync()
    DB-->>UoW: rows saved
    H->>Mail: SendAsync(confirmation)
    H-->>Ctrl: order id (Guid)
    Ctrl-->>Client: 201 Created + Location: /api/orders/{id}
```

### 3. Read flow: get an order (`GET /api/orders/{id}`)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant Ctrl as OrdersController<br/>(Presentation)
    participant H as GetOrderByIdQueryHandler<br/>(Application)
    participant Repo as OrderRepository<br/>(Persistence)
    participant DB as AppDbContext

    Client->>Ctrl: GET /api/orders/{id}
    Ctrl->>H: Handle(GetOrderByIdQuery)
    H->>Repo: GetByIdAsync(id)
    Repo->>DB: query Orders (+ owned Items)
    DB-->>Repo: Order entity
    Repo-->>H: Order (or null → NotFoundException → 404)
    H->>H: order.ToDto()
    H-->>Ctrl: OrderDto
    Ctrl-->>Client: 200 OK + JSON
```

Queries return **DTOs**, never entities, so the Domain model is never exposed outside the Application layer.

### 4. Error flow: breaking a business rule (cancel an order twice)

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant EH as GlobalExceptionHandler<br/>(Presentation)
    participant Ctrl as OrdersController<br/>(Presentation)
    participant H as CancelOrderCommandHandler<br/>(Application)
    participant Repo as OrderRepository<br/>(Persistence)
    participant O as Order<br/>(Domain)

    Client->>Ctrl: POST /api/orders/{id}/cancel
    Ctrl->>H: Handle(CancelOrderCommand)
    H->>Repo: GetByIdAsync(id)
    Repo-->>H: Order (Status = Cancelled)
    H->>O: Cancel()
    O--xH: throws DomainException("Order is already cancelled.")
    H--xCtrl: exception bubbles up (no try/catch)
    Ctrl--xEH: exception bubbles up
    EH-->>Client: 422 Unprocessable Entity (ProblemDetails JSON)
```

No layer catches the exception itself. It travels up to the Presentation layer, and `GlobalExceptionHandler` turns it into the right HTTP status:

| Exception | Thrown by | HTTP status |
|---|---|---|
| `ValidationException` | Application (validator) | 400 |
| `NotFoundException` | Application (handler) | 404 |
| `ConcurrencyConflictException` | Application (stale version) or Persistence (save-time race) | 409 |
| `DomainException` | Domain (entity / value object) | 422 |
| anything else | any layer | 500 |

---

## Sample solution

This repo has a working .NET 10 example of every layer above, built around one feature: **Orders**.

### Run it

```bash
dotnet build
dotnet test                                # 22 unit tests (Domain + Application)
dotnet run --project src/CleanArch.Api     # http://localhost:5257
```

Then open [src/CleanArch.Api/CleanArch.Api.http](src/CleanArch.Api/CleanArch.Api.http) in VS Code (REST Client extension) or Visual Studio and send the requests. The sample uses **SQLite**: the database file `cleanarch.db` is created automatically on first run, so no setup is needed. Delete the file to start fresh.

### Worked example: which logic goes in which layer?

**[docs/update-order-walkthrough.md](docs/update-order-walkthrough.md)** walks through `PUT /api/orders/{id}` (update an order). That operation has rules in every layer: input checks, an edit time window, a total limit, duplicate products, stale data, and two requests racing each other. For each rule it explains **why** it belongs in its layer.

### Project structure

```
CleanArch.slnx
├── src
│   ├── CleanArch.Domain            → references nothing
│   ├── CleanArch.Application       → Domain
│   ├── CleanArch.Persistence       → Application, Domain
│   ├── CleanArch.Infrastructure    → Application
│   └── CleanArch.Api (Presentation)→ Application (+ Persistence/Infrastructure for DI only)
└── tests
    └── CleanArch.Application.Tests → Application, Domain
```

### Where each concept lives

| Concept | File |
|---|---|
| **Domain** | |
| Entity with protected business rules | [Order.cs](src/CleanArch.Domain/Entities/Order.cs), [OrderItem.cs](src/CleanArch.Domain/Entities/OrderItem.cs) |
| Value object (immutable, equal by value) | [Money.cs](src/CleanArch.Domain/ValueObjects/Money.cs) |
| Enum | [OrderStatus.cs](src/CleanArch.Domain/Enums/OrderStatus.cs) |
| Base entity / domain exception | [BaseEntity.cs](src/CleanArch.Domain/Common/BaseEntity.cs), [DomainException.cs](src/CleanArch.Domain/Common/DomainException.cs) |
| **Application** | |
| Interfaces that outer layers implement | [Abstractions/](src/CleanArch.Application/Abstractions/) (`IOrderRepository`, `IUnitOfWork`, `IEmailService`, `IDateTimeProvider`) |
| Command + handler (changes state) | [CreateOrder/](src/CleanArch.Application/Orders/Commands/CreateOrder/), [UpdateOrder/](src/CleanArch.Application/Orders/Commands/UpdateOrder/), [CancelOrder/](src/CleanArch.Application/Orders/Commands/CancelOrder/) |
| Query + handler (reads only) | [GetOrderById/](src/CleanArch.Application/Orders/Queries/GetOrderById/), [GetOrders/](src/CleanArch.Application/Orders/Queries/GetOrders/) |
| Input validation | [CreateOrderCommandValidator.cs](src/CleanArch.Application/Orders/Commands/CreateOrder/CreateOrderCommandValidator.cs) |
| DTOs + mapping | [OrderDto.cs](src/CleanArch.Application/Orders/Dtos/OrderDto.cs), [OrderMappings.cs](src/CleanArch.Application/Orders/Dtos/OrderMappings.cs) |
| Application exceptions | [Common/Exceptions/](src/CleanArch.Application/Common/Exceptions/) |
| Service registration | [DependencyInjection.cs](src/CleanArch.Application/DependencyInjection.cs) |
| **Persistence** | |
| DbContext | [AppDbContext.cs](src/CleanArch.Persistence/AppDbContext.cs) |
| Entity configuration (Fluent API, owned value objects) | [OrderConfiguration.cs](src/CleanArch.Persistence/Configurations/OrderConfiguration.cs) |
| Repository implementation | [OrderRepository.cs](src/CleanArch.Persistence/Repositories/OrderRepository.cs) |
| Unit of Work | [UnitOfWork.cs](src/CleanArch.Persistence/UnitOfWork.cs) |
| **Infrastructure** | |
| Email service (logs instead of sending) | [LoggingEmailService.cs](src/CleanArch.Infrastructure/Services/LoggingEmailService.cs) |
| Clock | [SystemDateTimeProvider.cs](src/CleanArch.Infrastructure/Services/SystemDateTimeProvider.cs) |
| **Presentation** | |
| Thin controller | [OrdersController.cs](src/CleanArch.Api/Controllers/OrdersController.cs) |
| HTTP request contract | [CreateOrderRequest.cs](src/CleanArch.Api/Contracts/CreateOrderRequest.cs) |
| Exceptions → HTTP status codes | [GlobalExceptionHandler.cs](src/CleanArch.Api/Middleware/GlobalExceptionHandler.cs) |
| Composition root (wires all layers) | [Program.cs](src/CleanArch.Api/Program.cs) |
| **Testability** | |
| Use-case tests with fakes, no DB or web server | [CreateOrderCommandHandlerTests.cs](tests/CleanArch.Application.Tests/Orders/CreateOrderCommandHandlerTests.cs), [Fakes.cs](tests/CleanArch.Application.Tests/Fakes/Fakes.cs) |
| Domain rule tests | [OrderTests.cs](tests/CleanArch.Application.Tests/Domain/OrderTests.cs) |

### How errors map to HTTP

See [diagram 4 (error flow)](#4-error-flow-breaking-a-business-rule-cancel-an-order-twice) above.

### Try swapping a layer

- **Use a real database:** add `Microsoft.EntityFrameworkCore.SqlServer` to Persistence and change `UseSqlite(...)` to `UseSqlServer(...)` (and the connection string in `appsettings.json`) in [Persistence/DependencyInjection.cs](src/CleanArch.Persistence/DependencyInjection.cs). Domain, Application and the API don't change.
- **Send real email:** write a new `IEmailService` in Infrastructure and register it instead of `LoggingEmailService`. Again, nothing else changes.
