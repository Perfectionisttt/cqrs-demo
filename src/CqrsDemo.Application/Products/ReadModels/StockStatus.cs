namespace CqrsDemo.Application.Products.ReadModels;

/// <summary>
/// A value that only exists on the read side. The Product entity does not store it:
/// it is worked out from the stock quantity when the read row is written, so a query
/// never has to compute it again.
/// </summary>
public enum StockStatus
{
    OutOfStock = 0,
    LowStock = 1,
    InStock = 2
}
