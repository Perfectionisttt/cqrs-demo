using CqrsDemo.Application.Abstractions;
using CqrsDemo.Domain.Common;
using CqrsDemo.Domain.Products;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Products.Commands.CreateProduct;

public sealed class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly IWriteDbContext _writeDb;
    private readonly IProductProjectionWriter _projection;

    public CreateProductCommandHandler(
        IWriteDbContext writeDb,
        IProductProjectionWriter projection)
    {
        _writeDb = writeDb;
        _projection = projection;
    }

    public async Task<Guid> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        // 1. A rule that needs the database: the SKU must be unique.
        var sku = command.Sku.Trim().ToUpperInvariant();
        var skuAlreadyUsed = await _writeDb.Products
            .AnyAsync(product => product.Sku == sku, cancellationToken);

        if (skuAlreadyUsed)
        {
            throw new DomainException($"A product with SKU '{sku}' already exists.");
        }

        // 2. A rule that needs the database: the category must exist.
        var category = await _writeDb.Categories
            .FirstOrDefaultAsync(category => category.Id == command.CategoryId, cancellationToken);

        if (category is null)
        {
            throw new DomainException($"Category '{command.CategoryId}' does not exist.");
        }

        // 3. Create the entity. The entity checks the rest of the rules itself.
        var product = Product.Create(
            command.Name,
            command.Sku,
            command.Price,
            command.InitialStock,
            category.Id);

        // 4. Add it to the write table...
        _writeDb.Products.Add(product);

        // 5. ...and copy it into the read table. Both rows are saved together below.
        await _projection.SyncAsync(product, cancellationToken);

        // 6. One SaveChanges = one transaction, so the write row and the read row land together.
        await _writeDb.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}
