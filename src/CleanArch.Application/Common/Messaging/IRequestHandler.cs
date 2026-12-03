namespace CleanArch.Application.Common.Messaging;

/// <summary>One handler per use case (command or query).</summary>
public interface IRequestHandler<in TRequest, TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken = default);
}
