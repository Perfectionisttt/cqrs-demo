using CqrsDemo.Domain.Products;

namespace CqrsDemo.Application.Products.ReadModels;

/// <summary>
/// One flat row per product, shaped for reading, not for changing.
/// Compare it with the Product entity:
///   - it has CategoryName, so a query needs no join;
///   - it has StockStatus, already worked out;
///   - it has no behaviour, no rules, no methods that change anything.
/// </summary>
public class ProductReadModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    public StockStatus StockStatus { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    /// <summary>Builds a read row from a product that does not have one yet.</summary>
    public static ProductReadModel FromProduct(Product product, string categoryName)
    {
        var readModel = new ProductReadModel();
        readModel.Apply(product, categoryName);
        return readModel;
    }

    /// <summary>Copies the current state of the product into this row.</summary>
    public void Apply(Product product, string categoryName)
    {
        Id = product.Id;
        Name = product.Name;
        Sku = product.Sku;
        CategoryId = product.CategoryId;
        CategoryName = categoryName;
        Price = product.Price;
        StockQuantity = product.StockQuantity;
        StockStatus = CalculateStockStatus(product.StockQuantity);
        IsActive = product.IsActive;
        CreatedAtUtc = product.CreatedAtUtc;
        UpdatedAtUtc = product.UpdatedAtUtc;
    }

    private static StockStatus CalculateStockStatus(int stockQuantity)
    {
        if (stockQuantity <= 0)
        {
            return StockStatus.OutOfStock;
        }

        return stockQuantity <= Product.LowStockThreshold
            ? StockStatus.LowStock
            : StockStatus.InStock;
    }
}
