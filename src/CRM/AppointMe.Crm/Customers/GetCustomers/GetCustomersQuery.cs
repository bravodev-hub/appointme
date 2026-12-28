using AppointMe.Shared.Pagination;

namespace AppointMe.Crm.Customers.GetCustomers;

public class GetCustomersQuery
{
    public required string? Search { get; init; }
    public required PaginationFilter Pagination { get; init; }
}
