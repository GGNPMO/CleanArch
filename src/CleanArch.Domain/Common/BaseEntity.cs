namespace CleanArch.Domain.Common;

/// <summary>Base type for every entity: something with an identity that lasts over time.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
