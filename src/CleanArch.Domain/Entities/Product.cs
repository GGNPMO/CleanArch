using CleanArch.Domain.Common;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Domain.Entities;

/// <summary>Entity (and aggregate root): something that can be sold, with a price and stock level.</summary>
public sealed class Product : BaseEntity
{
    private Product() { } // for EF Core

    private Product(string sku, string name, Money price, int stock, DateTime createdAtUtc)
    {
        Sku = sku;
        Name = name;
        Price = price;
        StockQuantity = stock;
        CreatedAtUtc = createdAtUtc;
        IsActive = true;
    }

    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Money Price { get; private set; } = Money.Zero("USD");
    public int StockQuantity { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastModifiedAtUtc { get; private set; }

    public static Product Create(string sku, string name, Money price, int initialStock, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");
        if (initialStock < 0)
            throw new DomainException("Stock cannot be negative.");

        return new Product(sku.Trim().ToUpperInvariant(), name.Trim(), price, initialStock, createdAtUtc);
    }

    public void ChangePrice(Money newPrice, DateTime nowUtc)
    {
        if (newPrice.Currency != Price.Currency)
            throw new DomainException(
                $"New price currency {newPrice.Currency} does not match product currency {Price.Currency}.");

        Price = newPrice;
        LastModifiedAtUtc = nowUtc;
    }

    public void AddStock(int quantity, DateTime nowUtc)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity to add must be greater than zero.");

        StockQuantity += quantity;
        LastModifiedAtUtc = nowUtc;
    }

    public void RemoveStock(int quantity, DateTime nowUtc)
    {
        if (!IsActive)
            throw new DomainException("Cannot remove stock from a discontinued product.");
        if (quantity <= 0)
            throw new DomainException("Quantity to remove must be greater than zero.");
        if (quantity > StockQuantity)
            throw new DomainException(
                $"Only {StockQuantity} of '{Name}' in stock, cannot remove {quantity}.");

        StockQuantity -= quantity;
        LastModifiedAtUtc = nowUtc;
    }

    public void Discontinue(DateTime nowUtc)
    {
        if (!IsActive)
            throw new DomainException("Product is already discontinued.");

        IsActive = false;
        LastModifiedAtUtc = nowUtc;
    }
}
