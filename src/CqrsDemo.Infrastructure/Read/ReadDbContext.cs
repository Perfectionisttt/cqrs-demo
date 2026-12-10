using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Products.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Infrastructure.Read;

/// <summary>
/// The read side database. It maps the two read tables and nothing else.
/// That is deliberate: a query handler that asks for IReadDbContext cannot reach the
/// Products entity even if it wanted to. The compiler enforces the CQRS split.
/// </summary>
public sealed class ReadDbContext : DbContext, IReadDbContext
{
    public ReadDbContext(DbContextOptions<ReadDbContext> options) : base(options)
    {
    }

    public DbSet<ProductReadModel> ProductReadModels => Set<ProductReadModel>();

    public DbSet<CategoryReadModel> CategoryReadModels => Set<CategoryReadModel>();

    IQueryable<ProductReadModel> IReadDbContext.Products => ProductReadModels;

    IQueryable<CategoryReadModel> IReadDbContext.Categories => CategoryReadModels;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Write.Configurations.ProductReadModelConfiguration());
        modelBuilder.ApplyConfiguration(new Write.Configurations.CategoryReadModelConfiguration());
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Queries never change data, so there is nothing to track.
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }
}
