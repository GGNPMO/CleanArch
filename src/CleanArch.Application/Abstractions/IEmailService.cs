namespace CleanArch.Application.Abstractions;

/// <summary>Contract for sending email. Implemented in the Infrastructure layer.</summary>
public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}
