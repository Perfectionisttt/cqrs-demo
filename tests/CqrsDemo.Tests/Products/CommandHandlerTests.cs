using CqrsDemo.Application.Products.Commands.AdjustStock;
using CqrsDemo.Application.Products.Commands.CreateProduct;
using CqrsDemo.Application.Products.Commands.DeactivateProduct;
using CqrsDemo.Application.Products.Commands.UpdateProduct;
using CqrsDemo.Application.Products.ReadModels;
using CqrsDemo.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CqrsDemo.Tests.Products;

public sealed class CommandHandlerTests
{
    [Fact]
    public async Task CreateProduct_writes_the_entity_and_the_read_row()
    {
        await using var database = new TestDatabase();
        var category = await database.AddCategoryAsync("Accessories");

        var handler = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        var id = await handler.Handle(
            new CreateProductCommand("Wireless Mouse", "MOU-001", 24.99m, 40, category.Id),
            CancellationToken.None);

        // The write side...
        var product = await database.Write.Products.SingleAsync(p => p.Id == id);
        Assert.Equal("Wireless Mouse", product.Name);
        Assert.Equal("MOU-001", product.Sku);
        Assert.Equal(40, product.StockQuantity);

        // ...and the read side, written in the same SaveChanges.
        var readRow = await database.Write.ProductReadModels.SingleAsync(r => r.Id == id);
        Assert.Equal("Accessories", readRow.CategoryName);
        Assert.Equal(StockStatus.InStock, readRow.StockStatus);
    }

    [Fact]
    public async Task CreateProduct_rejects_a_sku_that_is_already_used()
    {
        await using var database = new TestDatabase();
        var category = await database.AddCategoryAsync();
        var handler = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        await handler.Handle(
            new CreateProductCommand("Monitor", "MON-001", 200m, 5, category.Id),
            CancellationToken.None);

        // Same SKU, different case: SKUs are compared in upper case, so this must fail.
        var exception = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new CreateProductCommand("Second Monitor", "mon-001", 250m, 5, category.Id),
            CancellationToken.None));

        Assert.Contains("MON-001", exception.Message);
    }

    [Fact]
    public async Task AdjustStock_keeps_the_read_status_in_step()
    {
        await using var database = new TestDatabase();
        var category = await database.AddCategoryAsync();
        var create = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        var id = await create.Handle(
            new CreateProductCommand("USB-C Hub", "HUB-001", 39m, 10, category.Id),
            CancellationToken.None);

        var adjust = new AdjustStockCommandHandler(database.Write, database.ProjectionWriter);

        // 10 -> 3: that is below the low stock threshold, so the read row must say LowStock.
        var quantity = await adjust.Handle(
            new AdjustStockCommand(id, -7, "Sold seven"), CancellationToken.None);
        Assert.Equal(3, quantity);

        var afterLow = await database.Read.ProductReadModels.SingleAsync(r => r.Id == id);
        Assert.Equal(StockStatus.LowStock, afterLow.StockStatus);

        // 3 -> 0: out of stock.
        await adjust.Handle(new AdjustStockCommand(id, -3, "Sold out"), CancellationToken.None);

        var afterEmpty = await database.Read.ProductReadModels.SingleAsync(r => r.Id == id);
        Assert.Equal(StockStatus.OutOfStock, afterEmpty.StockStatus);
        Assert.Equal(0, afterEmpty.StockQuantity);
    }

    [Fact]
    public async Task AdjustStock_cannot_take_stock_below_zero()
    {
        await using var database = new TestDatabase();
        var category = await database.AddCategoryAsync();
        var create = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        var id = await create.Handle(
            new CreateProductCommand("Laptop Stand", "STD-001", 32.75m, 2, category.Id),
            CancellationToken.None);

        var adjust = new AdjustStockCommandHandler(database.Write, database.ProjectionWriter);

        var exception = await Assert.ThrowsAsync<DomainException>(() => adjust.Handle(
            new AdjustStockCommand(id, -5, "Too many"), CancellationToken.None));

        Assert.Contains("only 2 in stock", exception.Message);
    }

    [Fact]
    public async Task UpdateProduct_and_Deactivate_change_the_read_row_too()
    {
        await using var database = new TestDatabase();
        var category = await database.AddCategoryAsync();
        var create = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        var id = await create.Handle(
            new CreateProductCommand("Old name", "NAM-001", 10m, 5, category.Id),
            CancellationToken.None);

        var update = new UpdateProductCommandHandler(database.Write, database.ProjectionWriter);
        await update.Handle(new UpdateProductCommand(id, "New name", 12.50m), CancellationToken.None);

        var updated = await database.Read.ProductReadModels.SingleAsync(r => r.Id == id);
        Assert.Equal("New name", updated.Name);
        Assert.Equal(12.50m, updated.Price);

        var deactivate = new DeactivateProductCommandHandler(database.Write, database.ProjectionWriter);
        await deactivate.Handle(new DeactivateProductCommand(id), CancellationToken.None);

        var inactive = await database.Read.ProductReadModels.SingleAsync(r => r.Id == id);
        Assert.False(inactive.IsActive);
    }
}
