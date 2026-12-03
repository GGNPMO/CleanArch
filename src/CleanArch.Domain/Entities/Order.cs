using CleanArch.Domain.Common;
using CleanArch.Domain.Enums;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Domain.Entities;

/// <summary>
/// Entity (and aggregate root). It protects its own rules: the only way to change
/// an Order is through its methods, so it can never get into an invalid state.
/// </summary>
public sealed class Order : BaseEntity
{
    /// <summary>Business policy: customers may change an order only within this time after creating it.</summary>
    public static readonly TimeSpan EditWindow = TimeSpan.FromHours(24);

    /// <summary>Business policy: no single order may be worth more than this.</summary>
    public const decimal MaxOrderTotal = 10_000m;

    private readonly List<OrderItem> _items = [];

    private Order() { } // for EF Core

    private Order(string customerEmail, string currency, DateTime createdAtUtc)
    {
        CustomerEmail = customerEmail;
        Currency = currency.ToUpperInvariant();
        CreatedAtUtc = createdAtUtc;
        Status = OrderStatus.Draft;
        Version = 1;
    }

    public string CustomerEmail { get; private set; } = string.Empty;
    public string Currency { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastModifiedAtUtc { get; private set; }
    public OrderStatus Status { get; private set; }

    /// <summary>
    /// Goes up by one on every change. Clients send back the version they last saw,
    /// so a change based on old data can be rejected (optimistic concurrency).
    /// </summary>
    public int Version { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total => SumOf(_items, Currency);

    public static Order Create(string customerEmail, string currency, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(customerEmail) || !customerEmail.Contains('@'))
            throw new DomainException("A valid customer email is required.");

        return new Order(customerEmail.Trim(), currency, createdAtUtc);
    }

    public void AddItem(string productName, int quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Items can only be added to a draft order.");

        var item = CreateValidItem(productName, quantity, unitPrice, _items);
        EnsureWithinTotalLimit([.. _items, item]);
        _items.Add(item);
    }

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only a draft order can be placed.");
        if (_items.Count == 0)
            throw new DomainException("An order must have at least one item.");

        Status = OrderStatus.Placed;
    }

    /// <summary>
    /// Replaces all items of a placed order.
    /// The time is passed in rather than read from the clock, so the Domain stays pure and easy to test.
    /// All-or-nothing: every rule is checked on the new list first, and the order changes only if all pass.
    /// </summary>
    public void UpdateItems(IReadOnlyCollection<OrderLine> lines, DateTime nowUtc)
    {
        // Rule 1: only a placed order can change (not a draft, not a cancelled one).
        if (Status != OrderStatus.Placed)
            throw new DomainException($"Only placed orders can be changed. This order is {Status}.");

        // Rule 2: changes are allowed only inside the edit window.
        if (nowUtc - CreatedAtUtc > EditWindow)
            throw new DomainException(
                $"Orders can only be changed within {EditWindow.TotalHours:0} hours of being placed.");

        // Rule 3: a placed order must keep at least one item. To remove everything, cancel it instead.
        if (lines.Count == 0)
            throw new DomainException("An order must have at least one item. Cancel the order instead.");

        // Rules 4 to 6, per line: valid product and quantity, same currency, no duplicate products.
        var newItems = new List<OrderItem>();
        foreach (var line in lines)
            newItems.Add(CreateValidItem(line.ProductName, line.Quantity, line.UnitPrice, newItems));

        // Rule 7: the new total must stay within the order limit.
        EnsureWithinTotalLimit(newItems);

        // Every rule passed, so apply the change.
        _items.Clear();
        _items.AddRange(newItems);
        LastModifiedAtUtc = nowUtc;
        Version++;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("Order is already cancelled.");

        Status = OrderStatus.Cancelled;
        Version++;
    }

    private OrderItem CreateValidItem(
        string productName, int quantity, Money unitPrice, IEnumerable<OrderItem> existingItems)
    {
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("Product name is required.");
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");
        if (unitPrice.Currency != Currency)
            throw new DomainException(
                $"Item currency {unitPrice.Currency} does not match order currency {Currency}.");

        var name = productName.Trim();
        if (existingItems.Any(i => string.Equals(i.ProductName, name, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Product '{name}' appears more than once. Combine it into one line.");

        return new OrderItem(name, quantity, unitPrice);
    }

    private void EnsureWithinTotalLimit(IEnumerable<OrderItem> items)
    {
        var total = SumOf(items, Currency);
        if (total.Amount > MaxOrderTotal)
            throw new DomainException(
                $"Order total {total} exceeds the maximum of {MaxOrderTotal:0.00} {Currency}.");
    }

    private static Money SumOf(IEnumerable<OrderItem> items, string currency) =>
        items.Aggregate(Money.Zero(currency), (sum, item) => sum.Add(item.LineTotal));
}
