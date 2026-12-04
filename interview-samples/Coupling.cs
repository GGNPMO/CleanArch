namespace InterviewSamples.Coupling;

// Coupling = how much one module depends on another. Listed worst -> best.
// Goal: LOW coupling.

// 1. CONTENT coupling (worst): one class reaches into another's internals.
public class BadAccount { public decimal balance; }                 // public field
public class BadBank { public void Hack(BadAccount a) => a.balance = 1_000_000; }

// 2. COMMON (global) coupling: modules share global mutable state.
public static class GlobalConfig { public static decimal TaxRate = 0.1m; }
public class BadInvoiceA { public decimal Tax(decimal x) => x * GlobalConfig.TaxRate; }
public class BadInvoiceB { public void Change() => GlobalConfig.TaxRate = 0.5m; } // silently breaks A

// 3. EXTERNAL coupling: depends on an external format/tool/protocol (file layout, API shape).
public class ExternalCoupled
{
    public string ReadCountry(string csvLine) => csvLine.Split(',')[7]; // breaks if column order changes
}

// 4. CONTROL coupling: caller passes a flag that controls the callee's logic.
public class ControlCoupled
{
    public void Notify(string msg, string type)   // "email" / "sms" flag
    {
        if (type == "email") Console.WriteLine($"Email: {msg}");
        else if (type == "sms") Console.WriteLine($"SMS: {msg}");
    }
}

// 5. STAMP (data-structure) coupling: whole object passed, only a part is used.
public record Customer(string Name, string Email, string Address, decimal CreditLimit);
public class StampCoupled { public void Greet(Customer c) => Console.WriteLine($"Hi {c.Name}"); }

// 6. DATA coupling (good): only the needed primitives are passed.
public class DataCoupled { public void Greet(string name) => Console.WriteLine($"Hi {name}"); }

// 7. MESSAGE coupling (best): communicate via interface / events; no knowledge of the other side.
public interface INotifier { void Send(string msg); }
public class EmailNotifier : INotifier { public void Send(string m) => Console.WriteLine($"Email: {m}"); }
public class SmsNotifier : INotifier { public void Send(string m) => Console.WriteLine($"SMS: {m}"); }
public class OrderService(INotifier notifier)        // dependency injection
{
    public void Place() => notifier.Send("Order placed");
}

public static class CouplingDemo
{
    public static void Run()
    {
        Console.WriteLine("--- COUPLING ---");
        var acc = new BadAccount(); new BadBank().Hack(acc);
        Console.WriteLine($"Content coupling: balance hacked to {acc.balance}");
        new ControlCoupled().Notify("hi", "sms");
        new StampCoupled().Greet(new Customer("Asha", "a@x.com", "Pune", 500));
        new DataCoupled().Greet("Asha");
        new OrderService(new EmailNotifier()).Place();   // swap to SmsNotifier with no change to OrderService
        new OrderService(new SmsNotifier()).Place();
    }
}
