using AppointMe.Shared.Pagination;

namespace AppointMe.Organizations.Employees.GetTeam;

public sealed record GetTeamRequest : PaginationRequest
{
    public string? Search { get; init; }
}
