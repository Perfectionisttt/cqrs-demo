using CqrsDemo.Application.Products.Commands.AdjustStock;
using CqrsDemo.Application.Products.Commands.CreateProduct;
using CqrsDemo.Application.Products.Commands.DeactivateProduct;
using CqrsDemo.Application.Products.Commands.UpdateProduct;
using CqrsDemo.Application.Products.Queries.GetCategories;
using CqrsDemo.Application.Products.Queries.GetProductById;
using CqrsDemo.Application.Products.Queries.GetProducts;
using MediatR;

namespace CqrsDemo.Api.Endpoints;

/// <summary>
/// The API is thin on purpose: each endpoint builds a command or a query, sends it through
/// MediatR and turns the result into an HTTP response. No business logic here, no database
/// code here. Read top to bottom: the commands are grouped first, the queries second.
/// </summary>
public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        MapCommands(group);
        MapQueries(group);

        return app;
    }

    // ---------------------------------------------------------------------
    // Commands: these change data. They return an id, a number, or nothing.
    // ---------------------------------------------------------------------
    private static void MapCommands(RouteGroupBuilder group)
    {
        group.MapPost("/", async (CreateProductCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var id = await sender.Send(command, cancellationToken);
                return Results.Created($"/api/products/{id}", new { id });
            })
            .WithName("CreateProduct")
            .WithSummary("Command: create a product.");

        group.MapPut("/{id:guid}", async (
                Guid id,
                UpdateProductRequest body,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                await sender.Send(new UpdateProductCommand(id, body.Name, body.Price), cancellationToken);
                return Results.NoContent();
            })
            .WithName("UpdateProduct")
            .WithSummary("Command: change a product's name and price.");

        group.MapPost("/{id:guid}/stock", async (
                Guid id,
                AdjustStockRequest body,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var newQuantity = await sender.Send(
                    new AdjustStockCommand(id, body.Delta, body.Reason), cancellationToken);

                return Results.Ok(new { id, stockQuantity = newQuantity });
            })
            .WithName("AdjustStock")
            .WithSummary("Command: add or remove stock. A negative delta removes stock.");

        group.MapPost("/{id:guid}/deactivate", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                await sender.Send(new DeactivateProductCommand(id), cancellationToken);
                return Results.NoContent();
            })
            .WithName("DeactivateProduct")
            .WithSummary("Command: stop offering a product without deleting it.");
    }

    // ---------------------------------------------------------------------
    // Queries: these only read. They never touch the write tables.
    // ---------------------------------------------------------------------
    private static void MapQueries(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            {
                var product = await sender.Send(new GetProductByIdQuery(id), cancellationToken);
                return product is null ? Results.NotFound() : Results.Ok(product);
            })
            .WithName("GetProductById")
            .WithSummary("Query: one product, read from the read table.");

        group.MapGet("/categories", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var categories = await sender.Send(new GetCategoriesQuery(), cancellationToken);
                return Results.Ok(categories);
            })
            .WithName("GetCategories")
            .WithSummary("Query: the categories you can pass as categoryId, with their fixed demo ids.");

        group.MapGet("/", async (
                string? search,
                Guid? categoryId,
                bool? inStockOnly,
                bool? includeInactive,
                int? page,
                int? pageSize,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(
                    new GetProductsQuery(
                        search,
                        categoryId,
                        inStockOnly ?? false,
                        includeInactive ?? false,
                        page ?? 1,
                        pageSize ?? 20),
                    cancellationToken);

                return Results.Ok(result);
            })
            .WithName("GetProducts")
            .WithSummary("Query: paged product list with search, filter and a precomputed stock status.");
    }
}
