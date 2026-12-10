namespace CqrsDemo.Application.Common.Models;

/// <summary>One page of results plus the numbers a UI needs to draw paging controls.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
