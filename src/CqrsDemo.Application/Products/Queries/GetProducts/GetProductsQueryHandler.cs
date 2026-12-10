using CqrsDemo.Application.Abstractions;
using CqrsDemo.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler
    : IRequestHandler<GetProductsQuery, PagedResult<ProductListItemDto>>
{
    private const int MaxPageSize = 100;

    private readonly IReadDbContext _readDb;

    public GetProductsQueryHandler(IReadDbContext readDb)
    {
        _readDb = readDb;
    }

    public async Task<PagedResult<ProductListItemDto>> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        // Start from the read table. Every filter below is added to the SQL, nothing is
        // loaded into memory and filtered afterwards.
        var products = _readDb.Products.AsNoTracking();

        if (!query.IncludeInactive)
        {
            products = products.Where(product => product.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            products = products.Where(product =>
                EF.Functions.Like(product.Name, term) ||
                EF.Functions.Like(product.Sku, term));
        }

        if (query.CategoryId is { } categoryId)
        {
            products = products.Where(product => product.CategoryId == categoryId);
        }

        if (query.InStockOnly)
        {
            products = products.Where(product => product.StockQuantity > 0);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > MaxPageSize ? 20 : query.PageSize;

        var totalCount = await products.CountAsync(cancellationToken);

        var items = await products
            .OrderBy(product => product.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(product => new ProductListItemDto(
                product.Id,
                product.Name,
                product.Sku,
                product.CategoryName,
                product.Price,
                product.StockQuantity,
                product.StockStatus))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductListItemDto>(items, page, pageSize, totalCount);
    }
}
