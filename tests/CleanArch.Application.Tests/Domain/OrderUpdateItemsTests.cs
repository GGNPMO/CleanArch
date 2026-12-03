using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Application.Tests.Domain;

/// <summary>Business rules for changing an order. Pure Domain tests: no fakes, no database.</summary>
public class OrderUpdateItemsTests
{
    private static readonly DateTime Created = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Order PlacedOrder()
    {
        var order = Order.Create("jane@example.com", "USD", Created);
        order.AddItem("Keyboard", 1, new Money(50m, "USD"));
        order.Place();
        return order;
    }

    private static OrderLine Line(string name, int qty, decimal price, string currency = "USD") =>
        new(name, qty, new Money(price, currency));

    [Fact]
    public void Valid_update_replaces_items_and_bumps_version()
    {
        var order = PlacedOrder();
        var now = Created.AddHours(2);

        order.UpdateItems([Line("Monitor", 2, 150m), Line("Cable", 3, 5m)], now);

        Assert.Equal(2, order.Items.Count);
        Assert.Equal(315m, order.Total.Amount);
        Assert.Equal(2, order.Version);
        Assert.Equal(now, order.LastModifiedAtUtc);
    }

    [Fact]
    public void Cannot_update_a_cancelled_order()
    {
        var order = PlacedOrder();
        order.Cancel();

        var ex = Assert.Throws<DomainException>(() => order.UpdateItems([Line("Mouse", 1, 10m)], Created));
        Assert.Contains("Cancelled", ex.Message);
    }

    [Fact]
    public void Can_update_on_the_last_moment_of_the_edit_window()
    {
        var order = PlacedOrder();
        order.UpdateItems([Line("Mouse", 1, 10m)], Created + Order.EditWindow);
        Assert.Equal(2, order.Version);
    }

    [Fact]
    public void Cannot_update_after_the_edit_window()
    {
        var order = PlacedOrder();
        var tooLate = Created + Order.EditWindow + TimeSpan.FromSeconds(1);

        var ex = Assert.Throws<DomainException>(() => order.UpdateItems([Line("Mouse", 1, 10m)], tooLate));
        Assert.Contains("within 24 hours", ex.Message);
    }

    [Fact]
    public void Cannot_remove_all_items()
    {
        Assert.Throws<DomainException>(() => PlacedOrder().UpdateItems([], Created));
    }

    [Fact]
    public void Cannot_exceed_the_order_total_limit()
    {
        var ex = Assert.Throws<DomainException>(() =>
            PlacedOrder().UpdateItems([Line("Server", 2, 5_000.01m)], Created));
        Assert.Contains("exceeds the maximum", ex.Message);
    }

    [Fact]
    public void Cannot_list_the_same_product_twice_ignoring_case()
    {
        var ex = Assert.Throws<DomainException>(() =>
            PlacedOrder().UpdateItems([Line("Mouse", 1, 10m), Line("  mouse ", 2, 10m)], Created));
        Assert.Contains("more than once", ex.Message);
    }

    [Fact]
    public void Cannot_use_a_different_currency()
    {
        Assert.Throws<DomainException>(() =>
            PlacedOrder().UpdateItems([Line("Mouse", 1, 10m, "EUR")], Created));
    }

    [Fact]
    public void Failed_update_leaves_the_order_unchanged()
    {
        var order = PlacedOrder();

        // The first line is valid and the second is a duplicate, so the whole update must be rejected.
        Assert.Throws<DomainException>(() =>
            order.UpdateItems([Line("Mouse", 1, 10m), Line("Mouse", 1, 10m)], Created));

        Assert.Equal("Keyboard", Assert.Single(order.Items).ProductName);
        Assert.Equal(1, order.Version);
        Assert.Null(order.LastModifiedAtUtc);
    }
}
