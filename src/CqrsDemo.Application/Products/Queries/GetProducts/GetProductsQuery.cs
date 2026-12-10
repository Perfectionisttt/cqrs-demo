using CqrsDemo.Application.Common.Models;
using MediatR;

namespace CqrsDemo.Application.Products.Queries.GetProducts;

/// <summary>
/// The product list: search, filter, paging. All of it is done in SQL against the read
/// table, so the response time does not depend on how many entities exist.
/// </summary>
public sealed record GetProductsQuery(
    string? Search,
    Guid? CategoryId,
    bool InStockOnly,
    bool IncludeInactive,
    int Page,
    int PageSize) : IRequest<PagedResult<ProductListItemDto>>;
