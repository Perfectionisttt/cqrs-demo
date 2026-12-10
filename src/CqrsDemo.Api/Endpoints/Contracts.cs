namespace CqrsDemo.Api.Endpoints;

/// <summary>
/// Request bodies for endpoints where the route carries part of the data (the id), so the
/// command itself cannot be bound directly from the body.
/// </summary>
public sealed record UpdateProductRequest(string Name, decimal Price);

public sealed record AdjustStockRequest(int Delta, string? Reason);
