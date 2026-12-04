# Interview Samples: Coupling, Cohesion & Threading (C# / .NET 10)

Small runnable code plus scenario-based answers.

```bash
dotnet run          # runs all three demos
```

| File | Topic |
|---|---|
| [Coupling.cs](Coupling.cs) | 7 types of coupling (worst to best) |
| [Cohesion.cs](Cohesion.cs) | 7 types of cohesion (worst to best) |
| [Threading.cs](Threading.cs) | race condition, deadlock, semaphore, concurrent collections, cancellation, channels, async |
| [Concurrency.cs](Concurrency.cs) | pessimistic vs optimistic concurrency control (last item in stock, edit-form conflict) |

---

## 1. Coupling

**Definition:** how much one module depends on another. **Goal: low coupling.**

| # | Type | Meaning | Example in code | Quality |
|---|---|---|---|---|
| 1 | Content | One class reads or changes another's internals | `BadBank` sets `BadAccount.balance` directly | Worst |
| 2 | Common | Modules share global mutable state | `GlobalConfig.TaxRate` | Very bad |
| 3 | External | Depends on an external format, tool or protocol | `csvLine.Split(',')[7]` | Bad |
| 4 | Control | Caller passes a flag that steers the callee's logic | `Notify(msg, "sms")` | Poor |
| 5 | Stamp | Whole object passed, only part used | `Greet(Customer c)` uses only `Name` | OK |
| 6 | Data | Only the needed values are passed | `Greet(string name)` | Good |
| 7 | Message | Talk through an interface or event | `OrderService(INotifier)` | Best |

### Scenario Q&A

**Q1. Changing the tax rate in one module broke invoices in another. Which coupling is this, and how do you fix it?**
This is *common coupling*. Both modules depend on `GlobalConfig.TaxRate`, so any writer can change the other's behaviour. Fix it by injecting an immutable `IOptions<TaxSettings>` or a `ITaxRateProvider`, so each consumer gets its own read-only view.

**Q2. `OrderService` calls `new SmtpClient()` directly. Now the business wants SMS as well. What is wrong?**
`OrderService` is tightly coupled to a concrete class. Extract `INotifier`, inject it through the constructor, and register the implementation in DI. Adding SMS then means one new class, with no edit to `OrderService`. This is message coupling and the Open/Closed Principle. It also lets tests use a fake notifier.

**Q3. A method has `if (type == "email") ... else if (type == "sms") ...`. Which coupling is this?**
*Control coupling*, because the caller knows how the callee works internally. Replace it with polymorphism (strategy pattern): one class per behaviour behind an interface.

**Q4. Why is passing the whole `Customer` to a method that only needs the name a problem?**
That is *stamp coupling*. The method now breaks if `Customer` changes, and it is harder to test because you must build a full `Customer`. Pass `string name`. Pass a DTO only when many fields are genuinely needed.

**Q5. Is all coupling bad?**
No. Some coupling is unavoidable, because modules must collaborate. Aim for the weakest coupling that still works, which means depending on abstractions (interfaces) and passing minimal data. In Clean Architecture, dependencies point inward: Domain knows nothing, Application knows Domain, and outer layers implement Application's interfaces.

**Q6. How do you reduce coupling in an existing codebase?**
Introduce interfaces at module boundaries, use dependency injection, remove static and global state, use events or messaging between bounded contexts, and apply the Law of Demeter (`a.B.C.D()` chains are a smell).

**Q7. How do you detect coupling?**
Use tools such as NDepend or the Visual Studio code metrics for class coupling. Warning signs are many `using` statements, a change in one class forcing edits in many others, and tests that need a lot of setup.

---

## 2. Cohesion

**Definition:** how strongly the members of one class or module belong together. **Goal: high cohesion.**

| # | Type | Meaning | Example in code | Quality |
|---|---|---|---|---|
All examples use one scenario: an online shop processing orders. Each weak type shows the bad code and its refactor.

| # | Type | Meaning | Bad example → Refactor | Quality |
|---|---|---|---|---|
| 1 | Coincidental | Unrelated things grouped together | `CommonHelper` (price format, email check, shipping, password) → `EmailAddress` value object, `ShippingCostCalculator` | Worst |
| 2 | Logical | Same category, chosen by a flag | `ReportExporter.Export("csv"/"json")` → `IOrderExporter` + `CsvOrderExporter`, `JsonOrderExporter` | Poor |
| 3 | Temporal | Grouped because they run at the same time | `AppStartup.Initialize()` → `IStartupTask` classes + `StartupRunner` | Poor |
| 4 | Procedural | Steps in a required order, different data | `LoginHandler.OnLogin` also purges carts and refreshes rates → `LoginService` publishes `UserLoggedIn` | Fair |
| 5 | Communicational | Different jobs on the same data | `CustomerSummaryService` (order count, spend, loyalty points) | Good |
| 6 | Sequential | Output of one step feeds the next | `OrderImportPipeline`: read CSV → parse → reject invalid | Better |
| 7 | Functional | Everything serves one single task | `ShippingCostCalculator` | Best |

### Scenario Q&A

**Q1. Your team has a `Helper` or `Utils` class with 80 unrelated static methods. What is the problem?**
*Coincidental cohesion*. It becomes a dumping ground, causes merge conflicts, and every change risks unrelated callers. Split it by responsibility (`DateFormatter`, `EmailSender`, `GeometryCalculator`), or move each method to the class that owns the data it works on.

**Q2. A `UserService` handles registration, password hashing, sending emails, and writing audit logs. How do you refactor it?**
It violates the Single Responsibility Principle, which means low cohesion. Extract `IPasswordHasher`, `IEmailSender`, and `IAuditLogger`. Keep `UserService` as an orchestrator for the register-user use case. Each piece is now functionally cohesive and testable alone.

**Q3. Is a class named `Startup` that initialises logging, cache, and a timer a design problem?**
It is *temporal cohesion*. The tasks only share "when", not "why". It is acceptable for composition-root code, but keep each task in its own class and have `Startup` just call them.

**Q4. What is the relationship between coupling and cohesion?**
They usually move together. High cohesion tends to give low coupling, because a focused class needs fewer collaborators. Low cohesion tends to give high coupling, because a class that does many things depends on many things. The target is high cohesion and low coupling.

**Q5. Can a class be too cohesive, meaning too small?**
Yes, over-splitting creates many tiny classes with heavy wiring and indirection. Group by reason to change, not by method count. If two things always change together, keep them together.

**Q6. How do you measure cohesion?**
LCOM (Lack of Cohesion of Methods) is the standard metric. Low LCOM means methods use the same fields. In practice, ask whether you can describe the class in one sentence without using "and".

---

## 3. Threading

### Core concepts

| Concept | One-liner |
|---|---|
| Process vs Thread | A process owns memory; threads inside it share that memory. |
| Thread vs Task | A `Thread` is an OS thread. A `Task` is a unit of work scheduled on the thread pool. |
| Concurrency vs Parallelism | Concurrency is dealing with many things at once. Parallelism is doing many things at the same instant. |
| CPU-bound vs I/O-bound | CPU-bound work uses `Task.Run` or `Parallel`. I/O-bound work uses `async/await`, which does not hold a thread. |

### Scenario Q&A

**Q1. Two requests increment a shared counter 100,000 times each, and the result is less than expected. Why?**
This is a *race condition*. `x++` is read, add, write, so two threads can read the same value and one update is lost. The demo shows `unsafe=31874`. Fixes:
- `Interlocked.Increment(ref x)` is the fastest for a single number.
- `lock (obj) { x++; }` works for compound operations.
- Avoid sharing state at all (the best fix).

**Q2. The application hangs forever when two threads update accounts A and B at the same time. What happened, and how do you prevent it?**
A *deadlock*. Thread 1 holds A and waits for B, while thread 2 holds B and waits for A. The four conditions are mutual exclusion, hold and wait, no pre-emption, and circular wait. Prevent it by:
- Always acquiring locks in the same global order (for example, by account Id).
- Using timeouts (`Monitor.TryEnter`).
- Keeping lock scopes small and never calling unknown code inside a lock.

**Q3. What is the difference between `lock`, `Monitor`, `Mutex`, `Semaphore`, and `SemaphoreSlim`?**
- `lock` is shorthand for `Monitor.Enter/Exit` and works within one process.
- `Mutex` works across processes (for example, single-instance apps) and is slower.
- `Semaphore` allows N concurrent holders and works across processes.
- `SemaphoreSlim` is a lightweight in-process semaphore that supports `await WaitAsync()`. You cannot `await` inside a `lock`, so use it in async code.

**Q4. The downstream API allows only 3 concurrent calls, but you must process 1,000 items. How?**
Use `SemaphoreSlim(3)`. Each task does `await sem.WaitAsync()`, calls the API in a `try`, and calls `Release()` in `finally`. See the demo. `Parallel.ForEachAsync` with `MaxDegreeOfParallelism = 3` also works.

**Q5. What does `async/await` actually do? Does it create a thread?**
No. `await` registers a continuation and releases the current thread while the I/O is in flight. When the I/O completes, the continuation resumes on a pool thread. Three 300 ms delays awaited together took about 300 ms in the demo, not 900.

**Q6. Why is `.Result` or `.Wait()` on a task dangerous?**
It blocks a thread, and in contexts with a synchronization context (old ASP.NET, WinForms, WPF) it can *deadlock*, because the continuation needs the thread you are blocking. Use `await` all the way up ("async all the way"). In library code use `ConfigureAwait(false)`.

**Q7. `Task.Run` or `async` for reading a file or calling an API?**
- For I/O such as files, HTTP, or database calls, use a truly async API with `await`. `Task.Run` would only waste a pool thread.
- For CPU-heavy work such as image processing or hashing, use `Task.Run` (or `Parallel`) so the UI or request thread stays free.

**Q8. Many threads add to a `Dictionary<,>` and it throws or corrupts. What do you use?**
`Dictionary` is not thread-safe. Use `ConcurrentDictionary` and its atomic methods (`AddOrUpdate`, `GetOrAdd`). Be careful: the factory delegate of `GetOrAdd` can run more than once, so make it side-effect free or wrap the value in `Lazy<T>`. Other options are `ConcurrentQueue`, `ConcurrentBag`, `ImmutableList`, or a lock around a normal collection.

**Q9. A user clicks "Cancel" on a long export. How do you stop it?**
Use cooperative cancellation. Pass a `CancellationToken` down the call chain, check `token.ThrowIfCancellationRequested()` in loops, and pass it to async APIs. Calling `Thread.Abort` is not supported in modern .NET.

**Q10. One thread produces messages, another consumes them, and the producer is faster. How do you avoid unbounded memory?**
Use `Channel<T>` with `CreateBounded(capacity)`. When the channel is full, `WriteAsync` waits (back-pressure). `BlockingCollection<T>` is the older, blocking equivalent.

**Q11. What is `volatile`, and is it a substitute for `lock`?**
`volatile` only guarantees that reads and writes are not cached or reordered in certain ways. It does not make `x++` atomic. Use it for simple flags (for example, a `bool _stop`). Use `Interlocked` or `lock` for read-modify-write.

**Q12. What is thread starvation in ASP.NET Core and how do you cause it?**
The thread pool grows slowly. If many requests block threads (`.Result`, `Thread.Sleep`, synchronous I/O), no threads remain for new work, and latency spikes even though the CPU is idle. Fix it by using async I/O end to end.

**Q13. `Task.WhenAll` vs `Task.WhenAny`, and how are exceptions handled?**
- `WhenAll` completes when all tasks finish. `await` rethrows only the *first* exception. Inspect `task.Exception.InnerExceptions` for all of them.
- `WhenAny` completes when the first one finishes, which is useful for timeouts and racing replicas.

**Q14. How do you make a singleton thread-safe?**
Use `Lazy<T>` (thread-safe by default), a static readonly field (the CLR guarantees thread-safe type initialization), or register it as a singleton in DI. Avoid hand-written double-checked locking unless the field is `volatile`.

**Q15. Parallel.For seems slower than a normal for loop. Why?**
- The body is too cheap, so partitioning and scheduling overhead dominates.
- The threads contend on a lock or shared state.
- The work is I/O-bound, not CPU-bound.
Measure first, and use thread-local accumulation (`Parallel.For` with local init and finalize) to avoid contention.

**Q16. What is `ThreadLocal<T>` vs `AsyncLocal<T>`?**
`ThreadLocal<T>` is one value per OS thread, which breaks across `await` because the continuation may resume on another thread. `AsyncLocal<T>` flows with the async execution context, so use it for per-request data such as correlation IDs.

### Quick cheat sheet

| Problem | Tool |
|---|---|
| Atomic counter | `Interlocked` |
| Protect a critical section (sync) | `lock` |
| Protect a critical section (async) | `SemaphoreSlim(1)` |
| Limit concurrency | `SemaphoreSlim(N)` / `Parallel.ForEachAsync` |
| Shared collection | `ConcurrentDictionary`, `ConcurrentQueue` |
| Producer/consumer | `Channel<T>` |
| Stop work | `CancellationToken` |
| Wait for many | `Task.WhenAll` |
| Lazy thread-safe init | `Lazy<T>` |

---

## 4. Concurrency Control: Pessimistic vs Optimistic

**The problem: lost update.** Two users read the same row, both change it, and the second write silently overwrites the first.

Scenario in [Concurrency.cs](Concurrency.cs): **1 unit left in stock, Asha and Ravi click "Buy" at the same moment.**

```text
No control  | Asha: bought it | Ravi: bought it                        => sold 2 of 1, OVERSOLD!
Pessimistic | Asha: bought it | Ravi: out of stock (waited for lock)    => sold 1 of 1, correct
Optimistic  | Ravi: bought it (attempt 1) | Asha: out of stock (attempt 2) => sold 1 of 1, correct
```

| | Pessimistic | Optimistic |
|---|---|---|
| Assumption | Conflicts are **likely** | Conflicts are **rare** |
| How | **Lock the row before reading**; others wait | **No lock**; check a `Version` when saving |
| On conflict | Can't happen; the second user waits | Save affects 0 rows, so **retry** or **tell the user** |
| Cost | Blocking, lower throughput, deadlock risk, lock timeouts | Wasted work on conflict, retry logic |
| Works across HTTP requests? | **No** (you can't hold a DB lock while a user thinks) | **Yes** (version travels in the form or ETag) |
| Typical use | Seat/ticket booking at peak, bank balance, inventory hot spot, job queue | Edit forms, CRUD APIs, most business entities |

### How it looks in a real database

**Optimistic: SQL**
```sql
UPDATE Products
SET    Price = @price, Version = Version + 1
WHERE  Id = @id AND Version = @versionUserSaw;
-- @@ROWCOUNT = 0  =>  someone else changed it  =>  conflict (HTTP 409 / 412)
```

**Optimistic: EF Core**
```csharp
public class Product
{
    public int Id { get; set; }
    public decimal Price { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];   // SQL Server rowversion, auto-incremented
    // or: builder.Property(p => p.Version).IsConcurrencyToken();
}

try
{
    product.Price = newPrice;
    db.Entry(product).Property(p => p.RowVersion).OriginalValue = rowVersionFromClient;
    await db.SaveChangesAsync();          // EF adds "WHERE RowVersion = @original"
}
catch (DbUpdateConcurrencyException)
{
    return Conflict("Changed by someone else. Reload and try again.");
}
```
The main CleanArch project uses the same idea: `Order.Version` in [Order.cs](../src/CleanArch.Domain/Entities/Order.cs), together with `ConcurrencyConflictException`.

**Pessimistic: SQL Server / PostgreSQL**
```sql
BEGIN TRAN;
SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @id;  -- SQL Server
-- SELECT * FROM Products WHERE Id = @id FOR UPDATE;            -- PostgreSQL
UPDATE Products SET Stock = Stock - 1 WHERE Id = @id;
COMMIT;                                                          -- lock released here
```

**Pessimistic: EF Core** (EF has no built-in lock API, so use raw SQL inside a transaction)
```csharp
await using var tx = await db.Database.BeginTransactionAsync();
var p = await db.Products
    .FromSql($"SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
    .SingleAsync();
if (p.Stock <= 0) return OutOfStock();
p.Stock--;
await db.SaveChangesAsync();
await tx.CommitAsync();
```

**Often the best answer: a single atomic UPDATE (no read at all)**
```sql
UPDATE Products SET Stock = Stock - 1 WHERE Id = @id AND Stock > 0;
-- 1 row => sold, 0 rows => out of stock. No lock held across round-trips, no retry.
```

### Scenario Q&A

**Q1. What is a lost update? Give a real example.**
Two admins open the same product page at version 1. Asha changes the price to 449 and saves. Ravi changes the description, but his form still holds the old price of 499, and he saves. Asha's price change disappears without any error. The edit-form demo shows optimistic control rejecting Ravi's save instead.

**Q2. You're building a product edit page in a web app. Which do you use?**
**Optimistic.** The user may keep the form open for 10 minutes, and holding a DB lock that long would block everyone. Send the `Version` (or ETag) with the form, include it in the `WHERE`, and return **409 Conflict** (or **412 Precondition Failed** with `If-Match`) if it doesn't match. Show the latest data and let the user re-apply the change. Don't retry automatically, because a human decision is involved.

**Q3. Flash sale: 100 units, 50,000 users in 1 minute. Which approach?**
Not plain optimistic, because almost every save would conflict and the retry storm wastes the database. The options, from best to worst:
- **Atomic conditional update**: `UPDATE ... SET Stock = Stock - 1 WHERE Stock > 0`.
- **Queue the requests**, so a single consumer per product removes contention entirely.
- **Redis `DECR`** as a fast gate in front of the database.
- **Pessimistic** row lock with a short timeout.

**Q4. Movie seat booking: two people pick seat A7 at once.**
For the final confirm step, use pessimistic locking (`SELECT ... FOR UPDATE` on the seat) or a unique constraint on `(ShowId, SeatNo)`. The database then rejects the second insert, which is the simplest option. For "hold this seat for 10 minutes while paying", use a **reservation row with an expiry time**, not a DB lock.

**Q5. Bank transfer from account A to B. Which approach, and what can go wrong?**
Pessimistic locking inside one transaction is common, because money needs to be correct and contention per account is moderate. The danger is **deadlock**: transfer A→B locks A then B, while B→A locks B then A. Fix it by always locking accounts **in the same order** (for example, lowest Id first), keeping transactions short, and setting lock timeouts.

**Q6. Optimistic save failed. Should the code retry automatically?**
Only when the operation can be **recomputed safely from fresh data** with no human input. Decrementing stock qualifies, as `OptimisticCheckout` shows by re-reading, re-checking, and retrying. Limit the number of attempts and add jitter or backoff. Never auto-retry an edit form, because you would overwrite the other user's change, which is the lost update you were trying to prevent.

**Q7. What do you use as the version token?**
- An integer `Version` column you increment yourself, as `Order.Version` does in this repo.
- A SQL Server `rowversion` / `[Timestamp]`, which the database updates automatically.
- PostgreSQL's `xmin` system column.
- A `LastModifiedUtc` timestamp works but is weaker, because of clock precision and two writes in the same tick.
- For HTTP, expose the version as an **ETag** and require **If-Match** on PUT/PATCH.

**Q8. Isn't a higher isolation level (Serializable) enough?**
Serializable prevents the anomaly, but the database does it by locking ranges (SQL Server) or by aborting one transaction (PostgreSQL SSI), which is concurrency control under the hood. It's expensive and applies to everything in the transaction. Explicit optimistic or pessimistic control is targeted at the rows that matter. Note that the default **Read Committed does not prevent lost updates**.

**Q9. Can C# `lock` replace database locking?**
Only with **one app instance**. A C# `lock` lives in one process's memory. With 3 web servers behind a load balancer, three different locks exist. Use database locks, optimistic versions, or a **distributed lock** (for example, Redis with RedLock, or SQL Server `sp_getapplock`).

**Q10. What are the downsides of pessimistic locking in a web API?**
- Threads and connections are held while waiting, so the connection pool runs out.
- There is a risk of deadlocks.
- A crashed client could hold locks; transactions must time out.
- Lower throughput.
Always keep the lock scope tiny: lock, read, write, commit. Never put an external call such as payment or email inside it.

**Q11. How do you choose, in one sentence?**
Use **optimistic by default**. Switch to **pessimistic** (or an atomic update or a queue) for a small set of **high-contention hot rows** where conflicts would be frequent, or where a failed attempt is expensive.
