namespace CleanArch.Application.Common.Exceptions;

/// <summary>Thrown when the input to a use case is invalid. Errors are grouped by field name.</summary>
public sealed class ValidationException(IDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}
