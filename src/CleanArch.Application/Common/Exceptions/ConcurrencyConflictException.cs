namespace CleanArch.Application.Common.Exceptions;

/// <summary>
/// The data was changed by someone else after the caller read it.
/// Thrown by Application (stale version sent) or by Persistence (a race detected at save time).
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? inner = null)
    : Exception(message, inner);
