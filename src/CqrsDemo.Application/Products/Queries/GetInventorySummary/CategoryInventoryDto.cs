namespace CqrsDemo.Application.Products.Queries.GetInventorySummary;

/// <summary>
/// A report row. Nothing like it exists on the write side: it is a GROUP BY result, and
/// there is no entity you could load to get these numbers.
/// </summary>
public sealed record CategoryInventoryDto(
    string CategoryName,
    int ProductCount,
    int TotalUnits,
    decimal InventoryValue,
    int OutOfStockCount);
