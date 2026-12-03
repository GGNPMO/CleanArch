namespace CleanArch.Application.Orders.Dtos;

/// <summary>Data returned to callers. Entities never leave the Application layer, only DTOs do.</summary>
public sealed record OrderDto(
    Guid Id,
    string CustomerEmail,
    string Status,
    DateTime CreatedAtUtc,
    decimal Total,
    string Currency,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderItemDto(string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
