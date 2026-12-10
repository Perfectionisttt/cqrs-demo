using CqrsDemo.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CqrsDemo.Application.Products.Queries.GetInventorySummary;

public sealed class GetInventorySummaryQueryHandler
    : IRequestHandler<GetInventorySummaryQuery, IReadOnlyList<CategoryInventoryDto>>
{
    private readonly IReadDbContext _readDb;

    public GetInventorySummaryQueryHandler(IReadDbContext readDb)
    {
        _readDb = readDb;
    }

    public async Task<IReadOnlyList<CategoryInventoryDto>> Handle(
        GetInventorySummaryQuery query,
        CancellationToken cancellationToken)
    {
        // The whole report is one SQL statement: GROUP BY category, COUNT, SUM.
        //
        // Why the (double) cast: SQLite stores decimal as text, so it refuses to SUM a
        // decimal column ("SQLite cannot apply aggregate operator 'Sum' on expressions of
        // type 'decimal'"). Casting to double lets the database do the adding; we cast back
        // to decimal for the response. On SQL Server or PostgreSQL you would sum the
        // decimal directly. Real shops often store money as integer minor units (cents)
        // for exactly this reason.
        var rows = await _readDb.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .GroupBy(product => product.CategoryName)
            .Select(group => new
            {
                CategoryName = group.Key,
                ProductCount = group.Count(),
                TotalUnits = group.Sum(product => product.StockQuantity),
                InventoryValue = group.Sum(product => (double)product.Price * product.StockQuantity),
                OutOfStockCount = group.Sum(product => product.StockQuantity == 0 ? 1 : 0)
            })
            .OrderByDescending(row => row.InventoryValue)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CategoryInventoryDto(
                row.CategoryName,
                row.ProductCount,
                row.TotalUnits,
                (decimal)row.InventoryValue,
                row.OutOfStockCount))
            .ToList();
    }
}
