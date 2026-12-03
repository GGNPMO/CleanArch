using CleanArch.Application.Common.Messaging;
using CleanArch.Application.Orders.Commands.CancelOrder;
using CleanArch.Application.Orders.Commands.CreateOrder;
using CleanArch.Application.Orders.Commands.UpdateOrder;
using CleanArch.Application.Orders.Dtos;
using CleanArch.Application.Orders.Queries.GetOrderById;
using CleanArch.Application.Orders.Queries.GetOrders;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArch.Application;

public static class DependencyInjection
{
    /// <summary>Registers the use cases. Called from the Presentation layer's Program.cs.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateOrderCommandValidator>();
        services.AddScoped<IRequestHandler<CreateOrderCommand, Guid>, CreateOrderCommandHandler>();
        services.AddScoped<UpdateOrderCommandValidator>();
        services.AddScoped<IRequestHandler<UpdateOrderCommand, OrderDto>, UpdateOrderCommandHandler>();
        services.AddScoped<IRequestHandler<CancelOrderCommand, bool>, CancelOrderCommandHandler>();
        services.AddScoped<IRequestHandler<GetOrderByIdQuery, OrderDto>, GetOrderByIdQueryHandler>();
        services.AddScoped<IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderDto>>, GetOrdersQueryHandler>();
        return services;
    }
}
