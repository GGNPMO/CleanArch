namespace CleanArch.Domain.Common;

/// <summary>Thrown when a business rule is broken (e.g. adding items to a cancelled order).</summary>
public sealed class DomainException(string message) : Exception(message);
