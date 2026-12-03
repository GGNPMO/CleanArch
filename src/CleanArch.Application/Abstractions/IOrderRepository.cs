using CleanArch.Domain.Entities;

namespace CleanArch.Application.Abstractions;

/// <summary>Contract for storing orders. Implemented in the Persistence layer.</summary>
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> ListAsync(CancellationToken cancellationToken = default);
}
