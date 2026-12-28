namespace AppointMe.Shared.Pagination;

public record PaginationRequest
{
    public int? Limit { get; init; }
    public int? Page { get; init; }
}

public static class PaginationRequestExtensions
{
    private const int DefaultLimit = 10;
    private const int DefaultPage = 1;

    extension(PaginationRequest request)
    {
        public PaginationFilter ToPaginationFilter()
        {
            return new PaginationFilter(request.Limit ?? DefaultLimit, request.Page ?? DefaultPage);
        }
    }
}
