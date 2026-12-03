namespace CleanArch.Application.Orders.Queries.GetOrderById;

/// <summary>Query: a request to read data. It never changes state.</summary>
public sealed record GetOrderByIdQuery(Guid OrderId);
