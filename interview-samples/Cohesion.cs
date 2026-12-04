using System.Text;
using System.Text.Json;

namespace InterviewSamples.Cohesion;

// Cohesion = how strongly the members of ONE class belong together. Goal: HIGH cohesion.
// All examples use one realistic scenario: an online shop that processes orders.
// Types are listed worst -> best. Each weak type shows the BAD code and how to refactor it.

public record OrderLine(string Sku, int Qty, decimal UnitPrice);

public record Order(int Id, string CustomerEmail, string Country, List<OrderLine> Lines)
{
    public decimal Subtotal => Lines.Sum(l => l.Qty * l.UnitPrice);
    public decimal WeightKg => Lines.Sum(l => l.Qty) * 0.5m;   // every item weighs 0.5 kg
}

// ─────────────────────────────────────────────────────────────────────────────
// 1. COINCIDENTAL (worst): members share nothing except the file they live in.
// Real-world smell: "CommonHelper" grows to thousands of lines, every team edits it,
// merge conflicts everywhere, and nobody knows what is safe to change.
// ─────────────────────────────────────────────────────────────────────────────
public static class CommonHelper
{
    public static string FormatPrice(decimal amount) => $"{amount:0.00} INR";
    public static bool IsValidEmail(string email) => email.Contains('@');
    public static decimal ShippingCost(decimal weightKg) => 5 + weightKg * 2;
    public static string NewPassword() => Guid.NewGuid().ToString("N")[..10];
}

// REFACTOR: move each method to the type that owns the concept.
// Email validation belongs to an EmailAddress value object; shipping goes to
// ShippingCostCalculator (see #7); password generation goes to a PasswordGenerator, etc.
public sealed record EmailAddress
{
    public string Value { get; }

    public EmailAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains('@'))
            throw new ArgumentException($"Invalid email: '{value}'");
        Value = value.Trim().ToLowerInvariant();
    }

    public override string ToString() => Value;
}

// ─────────────────────────────────────────────────────────────────────────────
// 2. LOGICAL: things of the same *category* ("export") in one method, chosen by a flag.
// Problem: adding PDF means editing this class; a CSV bug fix risks breaking JSON.
// ─────────────────────────────────────────────────────────────────────────────
public class ReportExporter
{
    public string Export(string format, IEnumerable<Order> orders) => format switch
    {
        "csv" => string.Join('\n', orders.Select(o => $"{o.Id},{o.CustomerEmail},{o.Subtotal}")),
        "json" => JsonSerializer.Serialize(orders.Select(o => new { o.Id, o.Subtotal })),
        _ => throw new NotSupportedException(format)
    };
}

// REFACTOR: one class per format behind an interface (strategy pattern).
// Each class now does exactly one thing; a new format is a new class, no edits elsewhere.
public interface IOrderExporter
{
    string Format { get; }
    string Export(IEnumerable<Order> orders);
}

public sealed class CsvOrderExporter : IOrderExporter
{
    public string Format => "csv";

    public string Export(IEnumerable<Order> orders)
    {
        var sb = new StringBuilder("Id,Email,Subtotal\n");
        foreach (var o in orders) sb.AppendLine($"{o.Id},{o.CustomerEmail},{o.Subtotal:0.00}");
        return sb.ToString().TrimEnd();
    }
}

public sealed class JsonOrderExporter : IOrderExporter
{
    public string Format => "json";

    public string Export(IEnumerable<Order> orders) =>
        JsonSerializer.Serialize(orders.Select(o => new { o.Id, o.CustomerEmail, o.Subtotal }));
}

// ─────────────────────────────────────────────────────────────────────────────
// 3. TEMPORAL: grouped only because they run at the same *time* (app start-up).
// Problem: one failing step blocks the rest, you can't test or reorder them separately.
// ─────────────────────────────────────────────────────────────────────────────
public class AppStartup
{
    public void Initialize()
    {
        Console.WriteLine("  load configuration");
        Console.WriteLine("  delete temp upload files older than 1 day");
        Console.WriteLine("  warm product price cache");
        Console.WriteLine("  start metrics timer");
    }
}

// REFACTOR: one class per task; a small runner only knows "run them all at start-up".
// (ASP.NET Core does exactly this with IHostedService.)
public interface IStartupTask
{
    string Name { get; }
    Task RunAsync(CancellationToken ct);
}

public sealed class WarmPriceCacheTask(Dictionary<string, decimal> cache) : IStartupTask
{
    public string Name => "Warm price cache";

    public Task RunAsync(CancellationToken ct)
    {
        cache["SKU-1"] = 499m;   // would come from the database
        cache["SKU-2"] = 1299m;
        return Task.CompletedTask;
    }
}

public sealed class CleanTempFilesTask : IStartupTask
{
    public string Name => "Clean temp files";
    public Task RunAsync(CancellationToken ct) => Task.CompletedTask; // would delete old files
}

public sealed class StartupRunner(IEnumerable<IStartupTask> tasks)
{
    public async Task RunAllAsync(CancellationToken ct = default)
    {
        foreach (var task in tasks)
        {
            await task.RunAsync(ct);
            Console.WriteLine($"  ✓ {task.Name}");
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 4. PROCEDURAL: steps that run in a fixed *order*, but each touches different data.
// Problem: "login" now also purges carts and refreshes exchange rates; a slow
// exchange-rate API makes login slow, and the class changes for 4 unrelated reasons.
// ─────────────────────────────────────────────────────────────────────────────
public class LoginHandler
{
    public void OnLogin(string userId)
    {
        Console.WriteLine($"  update last-login time for {userId}");  // users table
        Console.WriteLine("  purge expired carts of ALL users");       // carts table
        Console.WriteLine("  record analytics page view");             // analytics
        Console.WriteLine("  refresh currency exchange rates");        // external API
    }
}

// REFACTOR: login does only login work and publishes an event; the unrelated jobs
// become event handlers or scheduled background jobs.
public sealed record UserLoggedIn(string UserId, DateTime AtUtc);

public sealed class LoginService(Action<UserLoggedIn> publish)
{
    private readonly Dictionary<string, DateTime> _lastLogin = [];

    public void Login(string userId, DateTime nowUtc)
    {
        _lastLogin[userId] = nowUtc;
        publish(new UserLoggedIn(userId, nowUtc));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 5. COMMUNICATIONAL: different jobs, but all operate on the *same data* (a customer's orders).
// Acceptable — typical for a read-only dashboard/query service. Split it if writes,
// side effects or unrelated dependencies start creeping in.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class CustomerSummaryService(IReadOnlyList<Order> orders)
{
    private IEnumerable<Order> OrdersOf(EmailAddress email) =>
        orders.Where(o => o.CustomerEmail.Equals(email.Value, StringComparison.OrdinalIgnoreCase));

    public int OrderCount(EmailAddress email) => OrdersOf(email).Count();
    public decimal LifetimeSpend(EmailAddress email) => OrdersOf(email).Sum(o => o.Subtotal);
    public int LoyaltyPoints(EmailAddress email) => (int)(LifetimeSpend(email) / 100); // 1 point per 100
}

// ─────────────────────────────────────────────────────────────────────────────
// 6. SEQUENTIAL: the *output of one step is the input of the next* (a pipeline).
// Good: the steps are genuinely related, and each can be tested on its own.
// Scenario: import orders from a supplier CSV file.
// ─────────────────────────────────────────────────────────────────────────────
public sealed class OrderImportPipeline
{
    public IReadOnlyList<Order> Import(string csv)
    {
        var rows = ReadRows(csv);          // string      -> string[][]
        var orders = Parse(rows);          // string[][]  -> Order[]
        return RejectInvalid(orders);      // Order[]     -> valid Order[]
    }

    private static List<string[]> ReadRows(string csv) =>
        csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
           .Skip(1)                                  // header
           .Select(line => line.Split(','))
           .ToList();

    // Columns: id,email,country,sku,qty,price  (one line item per row, grouped by id)
    private static List<Order> Parse(List<string[]> rows) =>
        rows.GroupBy(r => int.Parse(r[0]))
            .Select(g => new Order(
                g.Key, g.First()[1], g.First()[2],
                g.Select(r => new OrderLine(r[3], int.Parse(r[4]), decimal.Parse(r[5]))).ToList()))
            .ToList();

    private static List<Order> RejectInvalid(List<Order> orders) =>
        orders.Where(o => o.CustomerEmail.Contains('@') && o.Lines.All(l => l.Qty > 0)).ToList();
}

// ─────────────────────────────────────────────────────────────────────────────
// 7. FUNCTIONAL (best): every member serves ONE well-defined task.
// Describable in one sentence with no "and": "calculates the shipping cost of an order".
// ─────────────────────────────────────────────────────────────────────────────
public sealed class ShippingCostCalculator
{
    private const decimal BaseFee = 50m;
    private const decimal PerKg = 20m;
    private const decimal FreeShippingFrom = 2000m;   // domestic orders only

    private static readonly Dictionary<string, decimal> InternationalSurcharge = new()
    {
        ["US"] = 600m, ["DE"] = 500m, ["AE"] = 300m
    };

    public decimal CostFor(Order order)
    {
        if (order.Country == "IN" && order.Subtotal >= FreeShippingFrom)
            return 0m;

        return BaseFee + order.WeightKg * PerKg + SurchargeFor(order.Country);
    }

    private static decimal SurchargeFor(string country) =>
        country == "IN" ? 0m : InternationalSurcharge.GetValueOrDefault(country, 800m);
}

// ─────────────────────────────────────────────────────────────────────────────
public static class CohesionDemo
{
    public static async Task Run()
    {
        Console.WriteLine("--- COHESION ---");

        // 6. Sequential: import orders (row 4 is invalid and gets rejected)
        const string csv = """
            id,email,country,sku,qty,price
            1,asha@shop.com,IN,SKU-1,2,499
            1,asha@shop.com,IN,SKU-2,1,1299
            2,ravi@shop.com,US,SKU-1,1,499
            3,not-an-email,IN,SKU-1,1,499
            """;
        var orders = new OrderImportPipeline().Import(csv);
        Console.WriteLine($"[Sequential] imported {orders.Count} valid orders (1 rejected)");

        // 7. Functional: shipping cost
        var shipping = new ShippingCostCalculator();
        foreach (var o in orders)
            Console.WriteLine($"[Functional] order {o.Id} ({o.Country}, subtotal {o.Subtotal}) shipping = {shipping.CostFor(o)}");

        // 5. Communicational: customer summary
        var asha = new EmailAddress("Asha@Shop.com");
        var summary = new CustomerSummaryService(orders);
        Console.WriteLine($"[Communicational] {asha}: {summary.OrderCount(asha)} order(s), " +
                          $"spend {summary.LifetimeSpend(asha)}, points {summary.LoyaltyPoints(asha)}");

        // 2. Logical -> refactored: pick an exporter by format
        IOrderExporter[] exporters = [new CsvOrderExporter(), new JsonOrderExporter()];
        foreach (var exporter in exporters)
            Console.WriteLine($"[Logical->Strategy] {exporter.Format}:\n{exporter.Export(orders)}");

        // 3. Temporal -> refactored: independent start-up tasks
        Console.WriteLine("[Temporal->Tasks]");
        var cache = new Dictionary<string, decimal>();
        await new StartupRunner([new WarmPriceCacheTask(cache), new CleanTempFilesTask()]).RunAllAsync();

        // 4. Procedural -> refactored: login publishes an event, others react
        var login = new LoginService(e => Console.WriteLine($"[Procedural->Event] {e.UserId} logged in, analytics handler notified"));
        login.Login("asha", DateTime.UtcNow);

        // 1. Coincidental -> refactored: validation lives in the EmailAddress value object
        try { _ = new EmailAddress("bad-email"); }
        catch (ArgumentException ex) { Console.WriteLine($"[Coincidental->ValueObject] {ex.Message}"); }
    }
}
