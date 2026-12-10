using MediatR;

namespace CqrsDemo.Application.Products.Commands.CreateProduct;

/// <summary>
/// A command is a request that changes something. It is named as an instruction and it
/// returns only what the caller needs to know: here, the id of the new product.
/// </summary>
public sealed record CreateProductCommand(
    string Name,
    string Sku,
    decimal Price,
    int InitialStock,
    Guid CategoryId) : IRequest<Guid>;
