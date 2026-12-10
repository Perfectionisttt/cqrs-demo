using CqrsDemo.Infrastructure.Write;
using CqrsDemo.Application.Products.ReadModels;
using CqrsDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Infrastructure.Persistence;

/// <summary>
/// Creates the database on first run and fills it with a few products, so the GET endpoints
/// return something the moment you start the app. Delete cqrs-demo.db to start over.
///
/// The three categories have fixed ids, so the examples in the README and in Swagger keep
/// working after you reset the database.
/// </summary>
public static class DbInitializer
{
    public static readonly Guid ElectronicsCategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid AccessoriesCategoryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid StationeryCategoryId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static async Task InitializeAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var electronics = Category.Seed(ElectronicsCategoryId, "Electronics");
        var accessories = Category.Seed(AccessoriesCategoryId, "Accessories");
        var stationery = Category.Seed(StationeryCategoryId, "Stationery");

        db.Categories.AddRange(electronics, accessories, stationery);

        db.CategoryReadModels.AddRange(
            new CategoryReadModel { Id = electronics.Id, Name = electronics.Name },
            new CategoryReadModel { Id = accessories.Id, Name = accessories.Name },
            new CategoryReadModel { Id = stationery.Id, Name = stationery.Name });

        var products = new[]
        {
            Product.Create("Wireless Mouse", "MOU-001", 24.99m, 40, accessories.Id),
            Product.Create("Mechanical Keyboard", "KEY-002", 89.50m, 12, accessories.Id),
            Product.Create("USB-C Hub", "HUB-003", 39.00m, 3, accessories.Id),
            Product.Create("27-inch Monitor", "MON-004", 219.00m, 7, electronics.Id),
            Product.Create("Laptop Stand", "STD-005", 32.75m, 0, accessories.Id),
            Product.Create("Noise Cancelling Headphones", "HDP-006", 149.00m, 5, electronics.Id),
            Product.Create("Notebook A5", "NTB-007", 4.50m, 120, stationery.Id),
            Product.Create("Ballpoint Pen Pack", "PEN-008", 3.20m, 0, stationery.Id),
        };

        db.Products.AddRange(products);

        // Seed the read table too, otherwise the GET endpoints would be empty until
        // something is changed through the API.
        foreach (var product in products)
        {
            var categoryName = product.CategoryId == electronics.Id ? electronics.Name
                : product.CategoryId == accessories.Id ? accessories.Name
                : stationery.Name;

            db.ProductReadModels.Add(ProductReadModel.FromProduct(product, categoryName));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
