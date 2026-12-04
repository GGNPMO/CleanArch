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
