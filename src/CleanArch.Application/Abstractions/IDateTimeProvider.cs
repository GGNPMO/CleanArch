namespace CleanArch.Application.Abstractions;

/// <summary>Hides the system clock so use cases can be tested with a fixed time. Implemented in Infrastructure.</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
