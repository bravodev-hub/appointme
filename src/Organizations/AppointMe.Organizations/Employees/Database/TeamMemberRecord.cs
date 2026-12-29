using System.Text.Json;
using AppointMe.Organizations.Invitations;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Employees.Database;

internal sealed record TeamMemberRecord
{
    public required Guid Id { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Email { get; init; }
    public required TeamMemberType Type { get; init; }
    public required DateTimeOffset RegistrationDate { get; init; }
    public Guid? UserId { get; init; }
    public required string Roles { get; init; }
}

internal static class TeamMemberRecordExtensions
{
    extension(TeamMemberRecord record)
    {
        internal TeamMemberDto ToDto()
        {
            // An invited person has no name yet.
            var personName = record.FirstName is null ? null : new PersonName(record.FirstName, record.LastName);
            return new TeamMemberDto
            {
                Id =
                    record.Type == TeamMemberType.Invitation
                        ? new ResourceId<EmployeeInvitationId>(new EmployeeInvitationId(record.Id))
                        : new ResourceId<EmployeeId>(new EmployeeId(record.Id)),
                FirstName = personName?.FirstName,
                LastName = personName?.LastName,
                FullName = personName?.FullName,
                Initials = personName?.Initials,
                Email = record.Email,
                Type = record.Type,
                RegistrationDate = record.RegistrationDate,
                Roles = JsonSerializer.Deserialize<string[]>(record.Roles)?.Select(Role.Create).ToArray() ?? [],
                UserId = record.UserId is { } userId ? new UserId(userId) : null,
            };
        }
    }
}
