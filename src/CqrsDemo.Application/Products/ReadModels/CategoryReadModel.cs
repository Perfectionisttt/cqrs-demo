namespace CqrsDemo.Application.Products.ReadModels;

/// <summary>
/// The read side's copy of a category: just the id and the name, which is all a dropdown
/// needs. Categories never change in this demo, so this table is filled once at startup
/// and no projection writer is needed for it.
/// </summary>
public class CategoryReadModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
