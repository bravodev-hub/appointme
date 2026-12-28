using AppointMe.Shared.Pagination;

namespace AppointMe.Crm.Customers.GetCustomers;

public sealed record GetCustomersRequest : PaginationRequest
{
    public string? Search { get; init; }
}
