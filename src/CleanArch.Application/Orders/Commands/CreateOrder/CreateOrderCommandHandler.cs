using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Messaging;
using CleanArch.Domain.Entities;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Application.Orders.Commands.CreateOrder;

/// <summary>
/// The use case. It coordinates the work: validate, build the domain object, save it, notify the customer.
/// It only uses interfaces, so it does not know about EF Core, SMTP, or the system clock.
/// </summary>
public sealed class CreateOrderCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IEmailService emailService,
    IDateTimeProvider clock,
    CreateOrderCommandValidator validator) : IRequestHandler<CreateOrderCommand, Guid>
{
    public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken cancellationToken = default)
    {
        validator.ValidateAndThrow(command);

        var order = Order.Create(command.CustomerEmail, command.Currency, clock.UtcNow);
        foreach (var item in command.Items)
            order.AddItem(item.ProductName, item.Quantity, new Money(item.UnitPrice, command.Currency));
        order.Place();

        await orders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await emailService.SendAsync(
            order.CustomerEmail,
            "Order confirmed",
            $"Thanks! Your order {order.Id} for {order.Total} has been placed.",
            cancellationToken);

        return order.Id;
    }
}
