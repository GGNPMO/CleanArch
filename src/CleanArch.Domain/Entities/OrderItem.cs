using CleanArch.Domain.Common;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Domain.Entities;

public sealed class OrderItem : BaseEntity
{
    private OrderItem() { } // for EF Core

    internal OrderItem(string productName, int quantity, Money unitPrice)
    {
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; } = null!;

    public Money LineTotal => UnitPrice.Multiply(Quantity);
}
