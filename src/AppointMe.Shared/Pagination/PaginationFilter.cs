namespace AppointMe.Shared.Pagination;

public sealed record PaginationFilter
{
    private const int MinLimit = 1;
    private const int MaxLimit = 100;

    private const int MinPage = 1;

    // Keeps the offset within an int.
    private const int MaxPage = int.MaxValue / MaxLimit;

    public PaginationFilter(int limit, int page)
    {
        Limit = Math.Clamp(limit, MinLimit, MaxLimit);
        Page = Math.Clamp(page, MinPage, MaxPage);
    }

    public int Limit { get; }
    public int Page { get; }
    public int Offset => Limit * (Page - 1);
}
