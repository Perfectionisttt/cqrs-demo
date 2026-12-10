using CqrsDemo.Application.Products.ReadModels;

namespace CqrsDemo.Application.Products.Queries.GetProducts;

/// <summary>
/// The row shape for a product list. Deliberately smaller than the details DTO: a list
/// does not need timestamps, and sending them would be wasted work.
/// </summary>
public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Sku,
    string CategoryName,
    decimal Price,
    int StockQuantity,
    StockStatus StockStatus);
