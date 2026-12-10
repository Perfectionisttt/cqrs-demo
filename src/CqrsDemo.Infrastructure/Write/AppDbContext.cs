using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Products.ReadModels;
using CqrsDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Infrastructure.Write;

/// <summary>
/// The write side database: entities plus the read tables, so one SaveChanges can update
/// both in the same transaction. Only command handlers (through IWriteDbContext) use it.
/// </summary>
public sealed class AppDbContext : DbContext, IWriteDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<ProductReadModel> ProductReadModels => Set<ProductReadModel>();

    public DbSet<CategoryReadModel> CategoryReadModels => Set<CategoryReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
