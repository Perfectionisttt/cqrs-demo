using CqrsDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Abstractions;

/// <summary>
/// The write side's database. It exposes the tables that hold entities, change tracking
/// included, because commands load an entity, change it and save it.
/// </summary>
public interface IWriteDbContext
{
    DbSet<Product> Products { get; }

    DbSet<Category> Categories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
