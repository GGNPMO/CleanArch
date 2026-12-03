namespace CleanArch.Api.Contracts;

/// <summary>
/// The HTTP request body. It is kept separate from the Application command
/// so the public API shape can change without touching the use case.
/// </summary>
public sealed record CreateOrderRequest(string CustomerEmail, string Currency, List<CreateOrderItemRequest> Items);

public sealed record CreateOrderItemRequest(string ProductName, int Quantity, decimal UnitPrice);
