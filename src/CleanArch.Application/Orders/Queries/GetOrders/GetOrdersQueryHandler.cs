using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Messaging;
using CleanArch.Application.Orders.Dtos;

namespace CleanArch.Application.Orders.Queries.GetOrders;

public sealed class GetOrdersQueryHandler(IOrderRepository orders)
    : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderDto>>
{
    public async Task<IReadOnlyList<OrderDto>> Handle(GetOrdersQuery query, CancellationToken cancellationToken = default)
    {
        var all = await orders.ListAsync(cancellationToken);
        return all.Select(o => o.ToDto()).ToList();
    }
}
