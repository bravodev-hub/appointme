using AppointMe.Organizations.Invitations;
using AppointMe.Organizations.Invitations.CancelInvitation;
using AppointMe.Organizations.Invitations.Database;
using AppointMe.Organizations.Invitations.InviteEmployee;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Invitations;

public class PendingInvitationsTests
{
    private static readonly DateTimeOffset InvitedAt = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly Email Invitee = new("invitee@example.com");

    [Fact]
    public void should_find_the_invitations_of_every_company()
    {
        EmployeeInvitation[] invitations = [CreateInvitation(), CreateInvitation()];

        Assert.Equal(invitations, invitations.AsQueryable().PendingFor(Invitee, InvitedAt));
    }

    [Fact]
    public void should_leave_out_an_expired_invitation()
    {
        var invitation = CreateInvitation();
        EmployeeInvitation[] invitations = [invitation];

        Assert.Single(invitations.AsQueryable().PendingFor(Invitee, invitation.ExpiresAt));
        Assert.Empty(invitations.AsQueryable().PendingFor(Invitee, invitation.ExpiresAt.AddSeconds(1)));
    }

    [Fact]
    public void should_leave_out_a_cancelled_invitation()
    {
        var invitation = CreateInvitation();
        invitation.Cancel();
        EmployeeInvitation[] invitations = [invitation];

        Assert.Empty(invitations.AsQueryable().PendingFor(Invitee, InvitedAt));
    }

    [Fact]
    public void should_leave_out_the_invitation_of_someone_else()
    {
        EmployeeInvitation[] invitations = [CreateInvitation()];

        Assert.Empty(invitations.AsQueryable().PendingFor(new Email("other@example.com"), InvitedAt));
    }

    private static EmployeeInvitation CreateInvitation() =>
        EmployeeInvitation.Create(
            companyId: new CompanyId(Guid.NewGuid()),
            email: Invitee,
            roles: [Role.Staff],
            invitedBy: new UserId(Guid.NewGuid()),
            now: InvitedAt,
            canManageSystemRoles: false
        );
}
