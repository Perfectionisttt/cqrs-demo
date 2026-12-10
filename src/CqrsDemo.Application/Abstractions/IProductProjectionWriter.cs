using CqrsDemo.Domain.Products;

namespace CqrsDemo.Application.Abstractions;

/// <summary>
/// Keeps the read table in step with the entity. Command handlers call this after they
/// change a product; it copies the new state into the read row. It does not save, so the
/// entity and the read row are written in the same SaveChanges (same transaction).
/// </summary>
public interface IProductProjectionWriter
{
    Task SyncAsync(Product product, CancellationToken cancellationToken);
}
