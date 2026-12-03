using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Orders.Commands.UpdateOrder;
using CleanArch.Application.Tests.Fakes;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Application.Tests.Orders;

/// <summary>Tests the use-case steps: validate, load, version check, delegate to Domain, save, notify.</summary>
public class UpdateOrderCommandHandlerTests
{
    private static readonly DateTime Created = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryOrderRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeEmailService _email = new();
    private readonly FixedClock _clock = new(Created.AddHours(1));
    private readonly Order _order;

    public UpdateOrderCommandHandlerTests()
    {
        _order = Order.Create("jane@example.com", "USD", Created);
        _order.AddItem("Keyboard", 1, new Money(50m, "USD"));
        _order.Place();
        _repo.Orders.Add(_order);
    }

    private UpdateOrderCommandHandler Handler() =>
        new(_repo, _uow, _email, _clock, new UpdateOrderCommandValidator());

    private UpdateOrderCommand Command(int version = 1, params UpdateOrderItem[] items) =>
        new(_order.Id, version, items.Length > 0 ? items : [new UpdateOrderItem("Monitor", 1, 150m)]);

    [Fact]
    public async Task Valid_update_saves_returns_new_version_and_emails_customer()
    {
        var dto = await Handler().Handle(Command());

        Assert.Equal(2, dto.Version);
        Assert.Equal(150m, dto.Total);
        Assert.Equal(_clock.UtcNow, dto.LastModifiedAtUtc);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal("Order updated", Assert.Single(_email.Sent).Subject);
    }

    [Fact]
    public async Task No_email_when_total_did_not_change()
    {
        // Same total (50), different item: the order is saved but the customer is not notified.
        await Handler().Handle(Command(1, new UpdateOrderItem("Headset", 2, 25m)));

        Assert.Equal(1, _uow.SaveCount);
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Bad_input_fails_validation_before_loading_the_order()
    {
        var command = new UpdateOrderCommand(Guid.Empty, 0, [new UpdateOrderItem("", 0, 0m)]);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Handler().Handle(command));

        Assert.Contains("OrderId", ex.Errors.Keys);
        Assert.Contains("Version", ex.Errors.Keys);
        Assert.Contains("Items[0].Quantity", ex.Errors.Keys);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Unknown_order_throws_not_found()
    {
        var command = new UpdateOrderCommand(Guid.NewGuid(), 1, [new UpdateOrderItem("Monitor", 1, 150m)]);
        await Assert.ThrowsAsync<NotFoundException>(() => Handler().Handle(command));
    }

    [Fact]
    public async Task Stale_version_throws_conflict_and_saves_nothing()
    {
        _order.UpdateItems([new OrderLine("Mouse", 1, new Money(10m, "USD"))], Created); // now version 2

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => Handler().Handle(Command(version: 1)));
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Domain_rule_violation_saves_nothing_and_sends_nothing()
    {
        _clock.UtcNow = Created.AddDays(2); // outside the 24-hour edit window

        await Assert.ThrowsAsync<DomainException>(() => Handler().Handle(Command()));
        Assert.Equal(0, _uow.SaveCount);
        Assert.Empty(_email.Sent);
    }
}
