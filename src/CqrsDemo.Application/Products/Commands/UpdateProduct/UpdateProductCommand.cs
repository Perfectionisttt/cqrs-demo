using MediatR;

namespace CqrsDemo.Application.Products.Commands.UpdateProduct;

/// <summary>
/// Changes the descriptive details of a product. Price has its own command on purpose:
/// one command, one intention. If you later want to log price changes, you only have to
/// touch ChangeProductPrice and nothing else.
/// </summary>
public sealed record UpdateProductCommand(Guid Id, string Name, decimal Price) : IRequest<Unit>;
