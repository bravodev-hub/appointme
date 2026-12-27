using AppointMe.Organizations.Contracts.Invitations.Events;
using AppointMe.Organizations.Invitations;
using AppointMe.Organizations.Invitations.AcceptInvitation;
using AppointMe.Organizations.Invitations.CancelInvitation;
using AppointMe.Organizations.Invitations.InviteEmployee;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Invitations;

public class CancelInvitationTests
{
    private static readonly DateTimeOffset InvitedAt = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    private readonly EmployeeInvitation _invitation = EmployeeInvitation.Create(
        companyId: new CompanyId(Guid.NewGuid()),
        email: new Email("invitee@example.com"),
        roles: [Role.Staff],
        invitedBy: new UserId(Guid.NewGuid()),
        now: InvitedAt,
        canManageSystemRoles: false
    );

    [Fact]
    public void should_mark_the_invitation_as_cancelled()
    {
        _invitation.Cancel();

        Assert.Equal(InvitationStatus.Cancelled, _invitation.Status);
        Assert.Contains(
            new EmployeeInvitationCancelled(_invitation.Id.Value, _invitation.CompanyId.Value),
            _invitation.Events
        );
    }

    [Fact]
    public void should_not_cancel_twice()
    {
        _invitation.Cancel();

        Assert.Throws<ValidationException>(() => _invitation.Cancel());
    }

    [Fact]
    public void should_not_accept_a_cancelled_invitation()
    {
        _invitation.Cancel();

        Assert.Throws<ValidationException>(() =>
            _invitation.Accept(new UserId(Guid.NewGuid()), InvitedAt.AddMinutes(1))
        );
    }
}
