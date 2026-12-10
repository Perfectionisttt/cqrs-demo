using MediatR;

namespace CqrsDemo.Application.Products.Queries.GetInventorySummary;

/// <summary>
/// The clearest example of the read side doing something the write side never does:
/// it aggregates. The database does the GROUP BY and SUM, the app gets a handful of rows.
/// </summary>
public sealed record GetInventorySummaryQuery : IRequest<IReadOnlyList<CategoryInventoryDto>>;
