using MediatR;

namespace CqrsDemo.Application.Products.Queries.GetCategories;

/// <summary>
/// A tiny query that exists so you can find the id of a category to use when you create a
/// product. It reads the category read table, not the write table.
/// </summary>
public sealed record GetCategoriesQuery : IRequest<IReadOnlyList<CategoryDto>>;
