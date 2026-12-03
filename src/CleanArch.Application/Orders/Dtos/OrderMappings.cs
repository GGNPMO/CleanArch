using CleanArch.Domain.Entities;

namespace CleanArch.Application.Orders.Dtos;

/// <summary>Maps entities to DTOs (a library like AutoMapper or Mapster could do this instead).</summary>
public static class OrderMappings
{
    public static OrderDto ToDto(this Order order) => new(
        order.Id,
        order.CustomerEmail,
        order.Status.ToString(),
        order.CreatedAtUtc,
        order.LastModifiedAtUtc,
        order.Version,
        order.Total.Amount,
        order.Currency,
        order.Items
            .Select(i => new OrderItemDto(i.ProductName, i.Quantity, i.UnitPrice.Amount, i.LineTotal.Amount))
            .ToList());
}
