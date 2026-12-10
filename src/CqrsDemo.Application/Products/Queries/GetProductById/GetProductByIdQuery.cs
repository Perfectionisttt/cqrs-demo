using MediatR;

namespace CqrsDemo.Application.Products.Queries.GetProductById;

/// <summary>
/// A query asks a question and never changes anything. It returns null when the product
/// does not exist; the endpoint turns null into 404.
/// </summary>
public sealed record GetProductByIdQuery(Guid Id) : IRequest<ProductDetailsDto?>;
