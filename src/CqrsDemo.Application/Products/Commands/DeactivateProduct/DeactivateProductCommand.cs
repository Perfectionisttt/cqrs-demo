using MediatR;

namespace CqrsDemo.Application.Products.Commands.DeactivateProduct;

/// <summary>
/// Soft delete. The row stays in the database, the product just stops being offered.
/// </summary>
public sealed record DeactivateProductCommand(Guid Id) : IRequest<Unit>;
