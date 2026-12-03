using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Persistence.Configurations;

/// <summary>
/// Tells EF Core how to store an Order. This mapping lives here, not in the Domain,
/// so the Domain classes do not need any database attributes.
/// </summary>
public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(256);
        builder.Property(o => o.Currency).IsRequired().HasMaxLength(3);
        builder.Property(o => o.Status).HasConversion<string>();
        builder.Ignore(o => o.Total); // calculated, not stored

        builder.OwnsMany(o => o.Items, items =>
        {
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey(i => i.Id);
            items.Property(i => i.Id).ValueGeneratedNever();
            items.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
            items.Ignore(i => i.LineTotal);

            // Value object stored as part of the OrderItem (no table or identity of its own).
            items.OwnsOne(i => i.UnitPrice, money =>
            {
                money.Property(m => m.Amount);
                money.Property(m => m.Currency).HasMaxLength(3);
            });
        });

        // Read and write Items through the private _items field.
        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
