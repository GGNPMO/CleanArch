namespace CleanArch.Api.Contracts;

/// <summary>HTTP body for PUT /api/orders/{id}. The order id comes from the URL, not the body.</summary>
public sealed record UpdateOrderRequest(int Version, List<UpdateOrderItemRequest> Items);

public sealed record UpdateOrderItemRequest(string ProductName, int Quantity, decimal UnitPrice);
