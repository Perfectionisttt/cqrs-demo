using CqrsDemo.Domain.Common;

namespace CqrsDemo.Domain.Products;

/// <summary>
/// The write side of the product. This is the aggregate root: nothing outside this class
/// changes a product, every change goes through one of the methods below, so the rules
/// live in one place and cannot be skipped.
/// </summary>
public sealed class Product
{
    // A product with this many units or fewer is reported as "low stock" on the read side.
    public const int LowStockThreshold = 5;

    // EF Core needs a parameterless constructor to rebuild an entity from the database.
    private Product()
    {
        Name = string.Empty;
        Sku = string.Empty;
    }

    private Product(Guid id, string name, string sku, decimal price, int stockQuantity, Guid categoryId)
    {
        Id = id;
        Name = name;
        Sku = sku;
        Price = price;
        StockQuantity = stockQuantity;
        CategoryId = categoryId;
        IsActive = true;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Stock keeping unit: the short code the shop uses for the product.</summary>
    public string Sku { get; private set; }

    public decimal Price { get; private set; }

    public int StockQuantity { get; private set; }

    public bool IsActive { get; private set; }

    public Guid CategoryId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Use this instead of a public constructor so the rules always run.</summary>
    public static Product Create(string name, string sku, decimal price, int initialStock, Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Product name is required.");
        }

        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainException("SKU is required.");
        }

        if (price <= 0)
        {
            throw new DomainException("Price must be greater than zero.");
        }

        if (initialStock < 0)
        {
            throw new DomainException("Initial stock cannot be negative.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new DomainException("A product must belong to a category.");
        }

        return new Product(
            Guid.NewGuid(),
            name.Trim(),
            sku.Trim().ToUpperInvariant(),
            price,
            initialStock,
            categoryId);
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Product name is required.");
        }

        Name = name.Trim();
        Touch();
    }

    public void ChangePrice(decimal newPrice)
    {
        if (newPrice <= 0)
        {
            throw new DomainException("Price must be greater than zero.");
        }

        Price = newPrice;
        Touch();
    }

    /// <summary>
    /// Adds or removes stock. A negative delta means "sell" or "remove".
    /// </summary>
    public void AdjustStock(int delta)
    {
        if (delta == 0)
        {
            throw new DomainException("Stock adjustment cannot be zero.");
        }

        if (StockQuantity + delta < 0)
        {
            throw new DomainException(
                $"Cannot remove {Math.Abs(delta)} units: only {StockQuantity} in stock.");
        }

        StockQuantity += delta;
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        Touch();
    }

    private void Touch() => UpdatedAtUtc = DateTime.UtcNow;
}
