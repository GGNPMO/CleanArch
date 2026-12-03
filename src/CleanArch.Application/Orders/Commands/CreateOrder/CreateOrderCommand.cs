namespace CleanArch.Application.Orders.Commands.CreateOrder;

/// <summary>Command: a request to change state. Returns the new order's id.</summary>
public sealed record CreateOrderCommand(
    string CustomerEmail,
    string Currency,
    IReadOnlyList<CreateOrderItem> Items);

public sealed record CreateOrderItem(string ProductName, int Quantity, decimal UnitPrice);
