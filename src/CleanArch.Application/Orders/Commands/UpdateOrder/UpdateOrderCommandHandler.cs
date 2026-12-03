using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Messaging;
using CleanArch.Application.Orders.Dtos;
using CleanArch.Domain.Entities;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Application.Orders.Commands.UpdateOrder;

/// <summary>
/// WHY HERE (Application): the handler coordinates the use case. It decides the ORDER of steps
/// and talks to the outside world through interfaces, but it makes no business decisions itself.
/// Every "is this change allowed?" question goes to the Order entity.
/// </summary>
public sealed class UpdateOrderCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IEmailService emailService,
    IDateTimeProvider clock,
    UpdateOrderCommandValidator validator) : IRequestHandler<UpdateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(UpdateOrderCommand command, CancellationToken cancellationToken = default)
    {
        // Step 1: check the input format (fast, and no database call needed).
        validator.ValidateAndThrow(command);

        // Step 2: load the order. "Does it exist?" is a use-case question, so the answer is a 404.
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken)
                    ?? throw new NotFoundException(nameof(Order), command.OrderId);

        // Step 3: stale-data check. The client edited version N but the order is now version M.
        // This is about the request, not a business rule, so it stays in Application.
        // (Persistence does a second, race-proof check when saving. See UnitOfWork.)
        if (order.Version != command.ExpectedVersion)
            throw new ConcurrencyConflictException(
                $"Order was changed by someone else (you have version {command.ExpectedVersion}, " +
                $"current is {order.Version}). Reload it and try again.");

        // Step 4: let the Domain decide. It enforces status, edit window, total limit and duplicates.
        // Application supplies the current time from the clock; the Domain never reads a clock itself.
        var oldTotal = order.Total;
        var lines = command.Items
            .Select(i => new OrderLine(i.ProductName, i.Quantity, new Money(i.UnitPrice, order.Currency)))
            .ToList();
        order.UpdateItems(lines, clock.UtcNow);

        // Step 5: save. Nothing is written if any step above threw.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Step 6: side effect after a successful save. Whether to email the customer is a choice
        // about this use case (notification policy), not a rule about orders, so it lives here.
        if (order.Total != oldTotal)
        {
            await emailService.SendAsync(
                order.CustomerEmail,
                "Order updated",
                $"Your order {order.Id} was updated. New total: {order.Total} (was {oldTotal}).",
                cancellationToken);
        }

        return order.ToDto();
    }
}
