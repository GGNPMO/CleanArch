namespace CleanArch.Domain.ValueObjects;

/// <summary>
/// The data for one order line, passed into <see cref="Entities.Order.UpdateItems"/>.
/// The Order turns each line into an OrderItem only after checking its rules.
/// </summary>
public sealed record OrderLine(string ProductName, int Quantity, Money UnitPrice);
