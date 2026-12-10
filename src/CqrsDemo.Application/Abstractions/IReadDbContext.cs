using CqrsDemo.Application.Products.ReadModels;

namespace CqrsDemo.Application.Abstractions;

/// <summary>
/// The read side's database. Notice what is missing: there is no Product here and no
/// SaveChanges. Queries can only see the flat read tables, so a query handler physically
/// cannot load an entity or change one. That is the split this demo is about.
/// </summary>
public interface IReadDbContext
{
    IQueryable<ProductReadModel> Products { get; }

    IQueryable<CategoryReadModel> Categories { get; }
}
