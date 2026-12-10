using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Products.ReadModels;
using CqrsDemo.Domain.Products;
using CqrsDemo.Infrastructure.Read;
using CqrsDemo.Infrastructure.Write;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Tests;

/// <summary>
/// A real SQLite database, held in memory, shared by the write context and the read context.
/// Using SQLite instead of EF's InMemory provider matters: the queries in this project use
/// EF.Functions.Like and GROUP BY, and those have to be translated by the real provider.
/// Each test gets its own database, so tests cannot affect each other.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        Write = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

        // Creates the schema in the in-memory database.
        Write.Database.EnsureCreated();

        Read = new ReadDbContext(
            new DbContextOptionsBuilder<ReadDbContext>().UseSqlite(_connection).Options);
    }

    public AppDbContext Write { get; }

    public ReadDbContext Read { get; }

    public IProductProjectionWriter ProjectionWriter => new ProductProjectionWriter(Write);

    public async Task<Category> AddCategoryAsync(string name = "Electronics")
    {
        var category = Category.Create(name);
        Write.Categories.Add(category);
        Write.CategoryReadModels.Add(new CategoryReadModel { Id = category.Id, Name = category.Name });
        await Write.SaveChangesAsync();
        return category;
    }

    public async ValueTask DisposeAsync()
    {
        await Write.DisposeAsync();
        await Read.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
