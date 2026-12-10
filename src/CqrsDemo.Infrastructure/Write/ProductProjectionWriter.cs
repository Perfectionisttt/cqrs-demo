using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Products.ReadModels;
using CqrsDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Infrastructure.Write;

/// <summary>
/// Copies a product into the read table.
///
/// In a large system this step is usually asynchronous: the command writes an event, a
/// separate process reads it and updates the read table, and the read side lags a little.
/// This demo keeps it synchronous and inside the same transaction so you can run one
/// process and still see the two sides separated. The seam is here: this class is the
/// only place that knows both sides, so replacing the body with "publish an event" is
/// the whole change.
/// </summary>
public sealed class ProductProjectionWriter : IProductProjectionWriter
{
    private readonly AppDbContext _db;

    public ProductProjectionWriter(AppDbContext db)
    {
        _db = db;
    }

    public async Task SyncAsync(Product product, CancellationToken cancellationToken)
    {
        var categoryName = await _db.Categories
            .Where(category => category.Id == product.CategoryId)
            .Select(category => category.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Uncategorized";

        var readModel = await _db.ProductReadModels
            .FirstOrDefaultAsync(row => row.Id == product.Id, cancellationToken);

        if (readModel is null)
        {
            _db.ProductReadModels.Add(ProductReadModel.FromProduct(product, categoryName));
        }
        else
        {
            readModel.Apply(product, categoryName);
        }

        // No SaveChanges here on purpose: the command handler saves, so the entity and
        // the read row are committed together.
    }
}
