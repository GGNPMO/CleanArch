using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Messaging;
using CleanArch.Application.Orders.Dtos;
using CleanArch.Domain.Entities;

namespace CleanArch.Application.Orders.Queries.GetOrderById;

public sealed class GetOrderByIdQueryHandler(IOrderRepository orders)
    : IRequestHandler<GetOrderByIdQuery, OrderDto>
{
    public async Task<OrderDto> Handle(GetOrderByIdQuery query, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(query.OrderId, cancellationToken)
                    ?? throw new NotFoundException(nameof(Order), query.OrderId);
        return order.ToDto();
    }
}
