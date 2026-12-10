using CqrsDemo.Domain.Common;

namespace CqrsDemo.Domain.Products;

/// <summary>
/// A simple lookup table. In this demo categories are seeded and never changed through
/// the API, so they only exist to give products a group and to let the read side show a
/// category name without a join.
/// </summary>
public sealed class Category
{
    private Category()
    {
        Name = string.Empty;
    }

    private Category(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public static Category Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Category name is required.");
        }

        return new Category(Guid.NewGuid(), name.Trim());
    }

    /// <summary>
    /// Only used by the demo seeder, so the three sample categories always get the same ids
    /// and the examples in the README keep working after you delete the database.
    /// </summary>
    public static Category Seed(Guid id, string name)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("A seeded category needs a fixed id.");
        }

        return new Category(id, name);
    }
}
