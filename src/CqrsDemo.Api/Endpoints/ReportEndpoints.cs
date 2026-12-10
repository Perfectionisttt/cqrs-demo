using CqrsDemo.Application.Products.Queries.GetInventorySummary;
using MediatR;

namespace CqrsDemo.Api.Endpoints;

/// <summary>
/// Reports are queries with a different shape: the database aggregates and the app receives
/// a few rows. There is no matching command anywhere in the project, which is exactly why
/// the read side is allowed to look different.
/// </summary>
public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports").WithTags("Reports");

        group.MapGet("/inventory", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var summary = await sender.Send(new GetInventorySummaryQuery(), cancellationToken);
                return Results.Ok(summary);
            })
            .WithName("GetInventorySummary")
            .WithSummary("Query: units and inventory value per category, grouped in SQL.");

        return app;
    }
}
