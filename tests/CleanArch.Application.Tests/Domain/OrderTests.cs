using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Application.Tests.Domain;

public class OrderTests
{
    private static Order NewOrder() => Order.Create("jane@example.com", "USD", DateTime.UtcNow);

    [Fact]
    public void Total_is_sum_of_line_totals()
    {
        var order = NewOrder();
        order.AddItem("Keyboard", 1, new Money(50m, "USD"));
        order.AddItem("Mouse", 2, new Money(20m, "USD"));

        Assert.Equal(new Money(90m, "USD"), order.Total);
    }

    [Fact]
    public void Cannot_place_an_empty_order()
    {
        var ex = Assert.Throws<DomainException>(() => NewOrder().Place());
        Assert.Contains("at least one item", ex.Message);
    }

    [Fact]
    public void Cannot_add_items_after_order_is_placed()
    {
        var order = NewOrder();
        order.AddItem("Keyboard", 1, new Money(50m, "USD"));
        order.Place();

        Assert.Throws<DomainException>(() => order.AddItem("Mouse", 1, new Money(20m, "USD")));
    }

    [Fact]
    public void Cannot_mix_currencies()
    {
        Assert.Throws<DomainException>(() => NewOrder().AddItem("Keyboard", 1, new Money(50m, "EUR")));
    }

    [Fact]
    public void Cannot_cancel_twice()
    {
        var order = NewOrder();
        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Throws<DomainException>(order.Cancel);
    }
}
