namespace CleanArch.Application.Abstractions;

/// <summary>Commits all changes made in one use case as a single transaction. Implemented in Persistence.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
