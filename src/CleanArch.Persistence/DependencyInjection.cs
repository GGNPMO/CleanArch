using CleanArch.Application.Abstractions;
using CleanArch.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArch.Persistence;

public static class DependencyInjection
{
    /// <summary>
    /// Wires the Application interfaces to their EF Core implementations.
    /// Uses an in-memory database so the sample runs with no setup. To use SQL Server,
    /// swap UseInMemoryDatabase for UseSqlServer. Nothing else in the solution changes.
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("CleanArchDb"));
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
