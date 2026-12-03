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
        builder.ToTable("Orders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(256);
        builder.Property(o => o.Currency).IsRequired().HasMaxLength(3);
        builder.Property(o => o.Status).HasConversion<string>();

        // SQLite does not store DateTimeKind, so mark values read back as UTC.
        builder.Property(o => o.CreatedAtUtc)
            .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        builder.Property(o => o.LastModifiedAtUtc)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        builder.Ignore(o => o.Total); // calculated, not stored

        // WHY HERE (Persistence): "check that nobody changed this row since I read it" can only be
        // done atomically by the database at save time. EF Core adds "WHERE Version = <loaded value>"
        // to the UPDATE, and if no row matches it throws DbUpdateConcurrencyException.
        builder.Property(o => o.Version).IsConcurrencyToken();

        builder.OwnsMany(o => o.Items, items =>
        {
            items.ToTable("OrderItems");
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey(i => i.Id);
            items.Property(i => i.Id).ValueGeneratedNever();
            items.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
            items.Ignore(i => i.LineTotal);

            // Value object stored as columns on the OrderItems table (no table or identity of its own).
            items.OwnsOne(i => i.UnitPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("UnitPrice");
                money.Property(m => m.Currency).HasColumnName("Currency").HasMaxLength(3);
            });
        });

        // Read and write Items through the private _items field.
        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
