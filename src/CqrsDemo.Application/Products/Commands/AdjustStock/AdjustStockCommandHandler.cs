using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Common.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Products.Commands.AdjustStock;

public sealed class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, int>
{
    private readonly IWriteDbContext _writeDb;
    private readonly IProductProjectionWriter _projection;

    public AdjustStockCommandHandler(
        IWriteDbContext writeDb,
        IProductProjectionWriter projection)
    {
        _writeDb = writeDb;
        _projection = projection;
    }

    public async Task<int> Handle(AdjustStockCommand command, CancellationToken cancellationToken)
    {
        var product = await _writeDb.Products
            .FirstOrDefaultAsync(product => product.Id == command.Id, cancellationToken);

        if (product is null)
        {
            throw new NotFoundException($"Product '{command.Id}' was not found.");
        }

        // "Stock cannot go below zero" lives in the entity, so it cannot be bypassed.
        product.AdjustStock(command.Delta);

        await _projection.SyncAsync(product, cancellationToken);
        await _writeDb.SaveChangesAsync(cancellationToken);

        return product.StockQuantity;
    }
}
