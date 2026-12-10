using CqrsDemo.Application.Products.ReadModels;

namespace CqrsDemo.Application.Products.Queries.GetProductById;

/// <summary>
/// A response DTO. It is a separate type from the entity so the shape of the API can
/// change without touching the domain, and so nothing outside can see the entity's rules.
/// </summary>
public sealed record ProductDetailsDto(
    Guid Id,
    string Name,
    string Sku,
    Guid CategoryId,
    string CategoryName,
    decimal Price,
    int StockQuantity,
    StockStatus StockStatus,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
