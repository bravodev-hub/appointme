using AppointMe.Shared.Pagination;

namespace AppointMe.Organizations.Employees.GetTeam;

public sealed record GetTeamResponse
{
    public required PagedResult<TeamMemberDto> Members { get; init; }
}
