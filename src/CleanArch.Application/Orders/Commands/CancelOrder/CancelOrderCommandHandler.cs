using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Messaging;
using CleanArch.Domain.Entities;

namespace CleanArch.Application.Orders.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler(IOrderRepository orders, IUnitOfWork unitOfWork)
    : IRequestHandler<CancelOrderCommand, bool>
{
    public async Task<bool> Handle(CancelOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken)
                    ?? throw new NotFoundException(nameof(Order), command.OrderId);

        order.Cancel(); // the Domain decides whether this is allowed
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
