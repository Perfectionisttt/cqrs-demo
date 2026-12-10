using CqrsDemo.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Products.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDetailsDto?>
{
    private readonly IReadDbContext _readDb;

    public GetProductByIdQueryHandler(IReadDbContext readDb)
    {
        _readDb = readDb;
    }

    public async Task<ProductDetailsDto?> Handle(GetProductByIdQuery query, CancellationToken cancellationToken)
    {
        // Note what this handler does NOT do: it does not load a Product entity, it does
        // not go through the aggregate, and it cannot save anything. It reads one row from
        // the read table and projects it straight into the DTO, in a single SQL query.
        return await _readDb.Products
            .AsNoTracking()
            .Where(product => product.Id == query.Id)
            .Select(product => new ProductDetailsDto(
                product.Id,
                product.Name,
                product.Sku,
                product.CategoryId,
                product.CategoryName,
                product.Price,
                product.StockQuantity,
                product.StockStatus,
                product.IsActive,
                product.CreatedAtUtc,
                product.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
