using CleanArch.Application.Abstractions;
using CleanArch.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // WHY HERE (Persistence): DbUpdateConcurrencyException is an EF Core type. If it escaped,
            // Application and Presentation would have to know about EF Core. Persistence turns it into
            // the Application's own exception, so the rest of the system stays database-agnostic.
            throw new ConcurrencyConflictException(
                "Order was changed by someone else while you were saving. Reload it and try again.", ex);
        }
    }
}
