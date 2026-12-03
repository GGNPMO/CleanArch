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
    private readonly List<OrderItem> _items = [];

    private Order() { } // for EF Core

    private Order(string customerEmail, string currency, DateTime createdAtUtc)
    {
        CustomerEmail = customerEmail;
        Currency = currency.ToUpperInvariant();
        CreatedAtUtc = createdAtUtc;
        Status = OrderStatus.Draft;
    }

    public string CustomerEmail { get; private set; } = string.Empty;
    public string Currency { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total =>
        _items.Aggregate(Money.Zero(Currency), (sum, item) => sum.Add(item.LineTotal));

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
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("Product name is required.");
        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");
        if (unitPrice.Currency != Currency)
            throw new DomainException($"Item currency {unitPrice.Currency} does not match order currency {Currency}.");

        _items.Add(new OrderItem(productName.Trim(), quantity, unitPrice));
    }

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only a draft order can be placed.");
        if (_items.Count == 0)
            throw new DomainException("An order must have at least one item.");

        Status = OrderStatus.Placed;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("Order is already cancelled.");

        Status = OrderStatus.Cancelled;
    }
}
