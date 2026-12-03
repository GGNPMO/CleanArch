namespace CleanArch.Application.Orders.Commands.UpdateOrder;

/// <summary>Replaces the items of an existing order.</summary>
/// <param name="ExpectedVersion">The order version the client last saw (from GET).</param>
public sealed record UpdateOrderCommand(
    Guid OrderId,
    int ExpectedVersion,
    IReadOnlyList<UpdateOrderItem> Items);

public sealed record UpdateOrderItem(string ProductName, int Quantity, decimal UnitPrice);
