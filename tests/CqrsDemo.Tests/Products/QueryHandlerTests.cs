using CqrsDemo.Application.Products.Commands.CreateProduct;
using CqrsDemo.Application.Products.Queries.GetCategories;
using CqrsDemo.Application.Products.Queries.GetInventorySummary;
using CqrsDemo.Application.Products.Queries.GetProductById;
using CqrsDemo.Application.Products.Queries.GetProducts;
using CqrsDemo.Application.Products.ReadModels;
using Xunit;

namespace CqrsDemo.Tests.Products;

public sealed class QueryHandlerTests
{
    private static async Task<TestDatabase> SeedAsync()
    {
        var database = new TestDatabase();

        var electronics = await database.AddCategoryAsync("Electronics");
        var stationery = await database.AddCategoryAsync("Stationery");

        var create = new CreateProductCommandHandler(database.Write, database.ProjectionWriter);

        await create.Handle(new CreateProductCommand("Monitor", "MON-001", 200m, 7, electronics.Id), CancellationToken.None);
        await create.Handle(new CreateProductCommand("Keyboard", "KEY-001", 50m, 0, electronics.Id), CancellationToken.None);
        await create.Handle(new CreateProductCommand("Notebook", "NTB-001", 5m, 100, stationery.Id), CancellationToken.None);

        return database;
    }

    [Fact]
    public async Task GetProducts_returns_a_page_with_the_precomputed_stock_status()
    {
        await using var database = await SeedAsync();
        var handler = new GetProductsQueryHandler(database.Read);

        var result = await handler.Handle(
            new GetProductsQuery(Search: null, CategoryId: null, InStockOnly: false, IncludeInactive: false, Page: 1, PageSize: 10),
            CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(1, result.TotalPages);

        var keyboard = result.Items.Single(item => item.Sku == "KEY-001");
        Assert.Equal(StockStatus.OutOfStock, keyboard.StockStatus);

        var notebook = result.Items.Single(item => item.Sku == "NTB-001");
        Assert.Equal(StockStatus.InStock, notebook.StockStatus);
    }

    [Fact]
    public async Task GetProducts_filters_and_pages_in_the_database()
    {
        await using var database = await SeedAsync();
        var handler = new GetProductsQueryHandler(database.Read);

        // Search is a LIKE over name and SKU.
        var searched = await handler.Handle(
            new GetProductsQuery("KEY", null, false, false, 1, 10), CancellationToken.None);
        Assert.Single(searched.Items);
        Assert.Equal("Keyboard", searched.Items[0].Name);

        // inStockOnly drops the keyboard, which has zero units.
        var inStock = await handler.Handle(
            new GetProductsQuery(null, null, true, false, 1, 10), CancellationToken.None);
        Assert.Equal(2, inStock.TotalCount);

        // Paging: page 2 of size 2 holds the third product only.
        var secondPage = await handler.Handle(
            new GetProductsQuery(null, null, false, false, 2, 2), CancellationToken.None);
        Assert.Single(secondPage.Items);
        Assert.Equal(2, secondPage.TotalPages);
    }

    [Fact]
    public async Task GetProductById_returns_null_for_an_unknown_id()
    {
        await using var database = await SeedAsync();
        var handler = new GetProductByIdQueryHandler(database.Read);

        var found = await handler.Handle(new GetProductByIdQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(found);
    }

    [Fact]
    public async Task GetCategories_reads_the_category_read_table()
    {
        await using var database = await SeedAsync();
        var handler = new GetCategoriesQueryHandler(database.Read);

        var categories = await handler.Handle(new GetCategoriesQuery(), CancellationToken.None);

        Assert.Equal(2, categories.Count);
        Assert.Equal(new[] { "Electronics", "Stationery" }, categories.Select(c => c.Name).ToArray());
    }

    [Fact]
    public async Task GetInventorySummary_groups_by_category()
    {
        await using var database = await SeedAsync();
        var handler = new GetInventorySummaryQueryHandler(database.Read);

        var summary = await handler.Handle(new GetInventorySummaryQuery(), CancellationToken.None);

        var electronics = summary.Single(row => row.CategoryName == "Electronics");
        Assert.Equal(2, electronics.ProductCount);
        Assert.Equal(7, electronics.TotalUnits);
        Assert.Equal(1400m, electronics.InventoryValue); // 200 * 7 + 50 * 0
        Assert.Equal(1, electronics.OutOfStockCount);

        var stationery = summary.Single(row => row.CategoryName == "Stationery");
        Assert.Equal(500m, stationery.InventoryValue); // 5 * 100
    }
}
