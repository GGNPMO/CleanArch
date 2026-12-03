using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Orders.Commands.CreateOrder;
using CleanArch.Application.Tests.Fakes;
using CleanArch.Domain.Enums;

namespace CleanArch.Application.Tests.Orders;

public class CreateOrderCommandHandlerTests
{
    private readonly InMemoryOrderRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeEmailService _email = new();
    private readonly DateTime _now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private CreateOrderCommandHandler CreateHandler() =>
        new(_repo, _uow, _email, new FixedClock(_now), new CreateOrderCommandValidator());

    [Fact]
    public async Task Valid_command_saves_placed_order_and_sends_email()
    {
        var command = new CreateOrderCommand("jane@example.com", "usd",
            [new CreateOrderItem("Keyboard", 1, 49.99m), new CreateOrderItem("Mouse", 2, 19.50m)]);

        var id = await CreateHandler().Handle(command);

        var order = Assert.Single(_repo.Orders);
        Assert.Equal(id, order.Id);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(88.99m, order.Total.Amount);
        Assert.Equal(_now, order.CreatedAtUtc);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal("jane@example.com", Assert.Single(_email.Sent).To);
    }

    [Fact]
    public async Task Invalid_command_throws_validation_exception_and_saves_nothing()
    {
        var command = new CreateOrderCommand("not-an-email", "US", []);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateHandler().Handle(command));

        Assert.Contains("CustomerEmail", ex.Errors.Keys);
        Assert.Contains("Currency", ex.Errors.Keys);
        Assert.Contains("Items", ex.Errors.Keys);
        Assert.Empty(_repo.Orders);
        Assert.Empty(_email.Sent);
    }
}
