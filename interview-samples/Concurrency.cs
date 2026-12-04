using System.Collections.Concurrent;

namespace InterviewSamples.Concurrency;

// Scenario: an online shop has ONE unit left of a product, and two customers click "Buy" at the same time.
// Also: two admins edit the price of the same product in their browsers at the same time.
//
// The "database" below is in memory, but each method maps to a real SQL statement (see comments),
// so the same ideas apply to SQL Server / PostgreSQL / EF Core. See README section 4.

public sealed record ProductRow(string Sku, int Stock, decimal Price, int Version);

public sealed class ConcurrencyConflictException(string message) : Exception(message);

/// <summary>Simulates a database table with row locks and version checks.</summary>
public sealed class ProductTable
{
    private readonly ConcurrentDictionary<string, ProductRow> _rows = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _rowLocks = new();

    public void Seed(ProductRow row) => _rows[row.Sku] = row;

    // SELECT * FROM Products WHERE Sku = @sku
    public ProductRow Read(string sku) => _rows[sku];

    // UPDATE Products SET Stock = @stock, Price = @price WHERE Sku = @sku
    // No check at all: the last writer silently wins.
    public void Update(ProductRow row) => _rows[row.Sku] = row with { Version = row.Version + 1 };

    // UPDATE Products SET ..., Version = Version + 1 WHERE Sku = @sku AND Version = @expectedVersion
    // Returns false when 0 rows were affected, i.e. someone else changed the row since we read it.
    public bool TryUpdate(ProductRow row, int expectedVersion)
    {
        var current = _rows[row.Sku];
        if (current.Version != expectedVersion) return false;
        return _rows.TryUpdate(row.Sku, row with { Version = expectedVersion + 1 }, current);
    }

    // BEGIN TRAN; SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Sku = @sku   (SQL Server)
    // BEGIN;      SELECT * FROM Products WHERE Sku = @sku FOR UPDATE                (PostgreSQL)
    // Anyone else asking for the same row lock WAITS until we commit (Dispose).
    public async Task<IDisposable> LockRowAsync(string sku, TimeSpan timeout)
    {
        var gate = _rowLocks.GetOrAdd(sku, _ => new SemaphoreSlim(1, 1));
        if (!await gate.WaitAsync(timeout))
            throw new TimeoutException($"Could not lock row {sku} within {timeout.TotalSeconds}s.");
        return new Releaser(gate);
    }

    private sealed class Releaser(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose() => gate.Release();
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 0. NO CONCURRENCY CONTROL: read, check, write. Both buyers read Stock = 1,
//    both pass the check, both write Stock = 0  =>  2 units sold, only 1 existed (LOST UPDATE).
// ─────────────────────────────────────────────────────────────────────────────
public sealed class NaiveCheckout(ProductTable db)
{
    public async Task<string> BuyAsync(string customer, string sku)
    {
        var p = db.Read(sku);
        await Task.Delay(50);                      // payment call / network latency
        if (p.Stock <= 0) return $"{customer}: out of stock";

        db.Update(p with { Stock = p.Stock - 1 });
        return $"{customer}: bought it";
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 1. PESSIMISTIC: "conflicts are likely, so lock first, then read and write".
//    The 2nd buyer WAITS for the lock, then reads the fresh Stock = 0 and is refused.
//    + never a conflict to handle   - others are blocked, risk of deadlocks, doesn't scale well
// ─────────────────────────────────────────────────────────────────────────────
public sealed class PessimisticCheckout(ProductTable db)
{
    public async Task<string> BuyAsync(string customer, string sku)
    {
        using (await db.LockRowAsync(sku, timeout: TimeSpan.FromSeconds(2)))   // keep the lock SHORT
        {
            var p = db.Read(sku);
            await Task.Delay(50);
            if (p.Stock <= 0) return $"{customer}: out of stock (waited for lock, then saw stock 0)";

            db.Update(p with { Stock = p.Stock - 1 });
            return $"{customer}: bought it";
        }                                                                        // COMMIT releases lock
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 2. OPTIMISTIC: "conflicts are rare, so don't lock; detect them when saving".
//    Both read Version 1. The 1st save succeeds (Version -> 2). The 2nd save finds
//    Version 2 != 1, affects 0 rows, re-reads, sees Stock = 0 and is refused.
//    + no locks, scales well, works across HTTP requests   - must handle conflicts (retry or tell user)
// ─────────────────────────────────────────────────────────────────────────────
public sealed class OptimisticCheckout(ProductTable db)
{
    private const int MaxAttempts = 3;

    public async Task<string> BuyAsync(string customer, string sku)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var p = db.Read(sku);                  // remember the version we saw
            await Task.Delay(50);
            if (p.Stock <= 0) return $"{customer}: out of stock (attempt {attempt})";

            if (db.TryUpdate(p with { Stock = p.Stock - 1 }, expectedVersion: p.Version))
                return $"{customer}: bought it (attempt {attempt})";

            // Conflict: someone changed the row. Safe to retry because we re-read and re-check.
        }
        return $"{customer}: too busy, please try again";
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 3. OPTIMISTIC across HTTP requests: the classic "edit form" case.
//    The page loads the product with its Version; the save sends that Version back
//    (as a hidden field or an If-Match ETag header). You can't hold a DB lock while
//    a human thinks for 5 minutes, so optimistic is the only sensible choice here.
//    No automatic retry: the user must see the other person's change first.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class ProductAdminService(ProductTable db)
{
    public ProductRow LoadForEdit(string sku) => db.Read(sku);

    public void ChangePrice(string sku, decimal newPrice, int versionUserSaw)
    {
        var current = db.Read(sku);
        if (!db.TryUpdate(current with { Price = newPrice }, versionUserSaw))
            throw new ConcurrencyConflictException(
                $"Product {sku} was changed by someone else (you saw v{versionUserSaw}, now v{db.Read(sku).Version}). " +
                "Reload and try again.");                                     // HTTP 409 / 412
    }
}

// ─────────────────────────────────────────────────────────────────────────────
public static class ConcurrencyDemo
{
    public static async Task Run()
    {
        Console.WriteLine("--- CONCURRENCY CONTROL (1 unit in stock, 2 buyers at once) ---");

        await Race("No control  ", db => new NaiveCheckout(db).BuyAsync);
        await Race("Pessimistic ", db => new PessimisticCheckout(db).BuyAsync);
        await Race("Optimistic  ", db => new OptimisticCheckout(db).BuyAsync);

        Console.WriteLine("--- Optimistic edit form (two admins change the price) ---");
        var db = new ProductTable();
        db.Seed(new ProductRow("SKU-1", Stock: 10, Price: 499m, Version: 1));
        var admin = new ProductAdminService(db);

        var asha = admin.LoadForEdit("SKU-1");   // both open the edit page: v1
        var ravi = admin.LoadForEdit("SKU-1");

        admin.ChangePrice("SKU-1", 449m, asha.Version);
        Console.WriteLine($"Asha saved price 449 -> now v{db.Read("SKU-1").Version}");
        try
        {
            admin.ChangePrice("SKU-1", 399m, ravi.Version);
        }
        catch (ConcurrencyConflictException ex)
        {
            Console.WriteLine($"Ravi rejected: {ex.Message}");
        }
        Console.WriteLine($"Final price {db.Read("SKU-1").Price} (Asha's change was NOT silently overwritten)");
    }

    private static async Task Race(string label, Func<ProductTable, Func<string, string, Task<string>>> makeBuy)
    {
        var db = new ProductTable();
        db.Seed(new ProductRow("SKU-1", Stock: 1, Price: 499m, Version: 1));
        var buy = makeBuy(db);

        var results = await Task.WhenAll(buy("Asha", "SKU-1"), buy("Ravi", "SKU-1"));
        var sold = results.Count(r => r.Contains("bought"));
        var verdict = sold > 1 ? "OVERSOLD!" : "correct";
        Console.WriteLine($"{label}| {string.Join(" | ", results)} => sold {sold} of 1, {verdict}");
    }
}
