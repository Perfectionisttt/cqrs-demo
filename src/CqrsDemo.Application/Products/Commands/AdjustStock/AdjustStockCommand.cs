using MediatR;

namespace CqrsDemo.Application.Products.Commands.AdjustStock;

/// <summary>
/// Adds or removes stock. A negative delta means "sell" or "remove".
/// Returns the new stock quantity so the caller does not have to query it back.
/// </summary>
public sealed record AdjustStockCommand(Guid Id, int Delta, string? Reason) : IRequest<int>;
