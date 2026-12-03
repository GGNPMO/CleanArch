using CleanArch.Application.Abstractions;
using CleanArch.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArch.Persistence;

public static class DependencyInjection
{
    /// <summary>
    /// Wires the Application interfaces to their EF Core implementations.
    /// Uses SQLite (a local file) so the sample runs with no setup but still has real transactions.
    /// To use SQL Server, swap UseSqlite for UseSqlServer. Nothing outside Persistence changes.
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }

    /// <summary>
    /// Creates the database and tables if they don't exist yet. Fine for a demo.
    /// A real app would use EF Core migrations instead.
    /// </summary>
    public static void EnsurePersistenceCreated(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }
}
