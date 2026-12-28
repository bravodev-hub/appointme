using AppointMe.Shared.Pagination;

namespace AppointMe.Crm.Customers.GetCustomers;

public sealed record GetCustomersResponse
{
    public required PagedResult<CustomerDto> Customers { get; init; }
}
