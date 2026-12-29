using AppointMe.Organizations.Employees;
using AppointMe.Organizations.Employees.Database;
using AppointMe.Organizations.Invitations;
using AppointMe.Shared.Identifiers;

namespace AppointMe.Organizations.Tests.Employees;

public class TeamMemberRecordTests
{
    [Fact]
    public void should_identify_an_employee_by_the_employee_id()
    {
        var record = NewRecord(TeamMemberType.Employee);

        var member = record.ToDto();

        Assert.Equal(new ResourceId<EmployeeId>(new EmployeeId(record.Id)), member.Id.Value);
    }

    [Fact]
    public void should_identify_an_invited_person_by_the_invitation_id()
    {
        var record = NewRecord(TeamMemberType.Invitation);

        var member = record.ToDto();

        Assert.Equal(new ResourceId<EmployeeInvitationId>(new EmployeeInvitationId(record.Id)), member.Id.Value);
    }

    private static TeamMemberRecord NewRecord(TeamMemberType type) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Email = "jane@example.com",
            Type = type,
            RegistrationDate = DateTimeOffset.UtcNow,
            Roles = """["Staff"]""",
        };
}
