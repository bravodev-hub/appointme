namespace AppointMe.Shared.Pagination;

public sealed record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public int TotalPages => Limit > 0 ? (int)Math.Ceiling(TotalCount / (decimal)Limit) : 1;
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int Limit { get; init; }
}

public static class PagingResultExtensions
{
    extension<T>(IEnumerable<T> items)
    {
        public PagedResult<T> ToPagedResult(PaginationFilter pagination, int totalCount)
        {
            return new PagedResult<T>
            {
                Items = [.. items],
                TotalCount = totalCount,
                Page = pagination.Page,
                Limit = pagination.Limit,
            };
        }
    }
}
