using CqrsDemo.Application.Abstractions;
using CqrsDemo.Infrastructure.Read;
using CqrsDemo.Infrastructure.Write;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CqrsDemo.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Two DbContexts, one SQLite file. The write context owns the schema and the entities;
    /// the read context only maps the read table. Both point at the same database so a
    /// student can open one file and see both sides next to each other.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddDbContext<ReadDbContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<IWriteDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IReadDbContext>(provider => provider.GetRequiredService<ReadDbContext>());
        services.AddScoped<IProductProjectionWriter, ProductProjectionWriter>();

        return services;
    }
}
