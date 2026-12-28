using AppointMe.Organizations.Invitations;
using AppointMe.Organizations.Invitations.InviteEmployee;
using AppointMe.Organizations.Invitations.ResendInvitation;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Invitations;

public class ResendInvitationTests
{
    private static readonly DateTimeOffset InvitedAt = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    private static EmployeeInvitation CreateInvitation() =>
        EmployeeInvitation.Create(
            companyId: new CompanyId(Guid.NewGuid()),
            email: new Email("invitee@example.com"),
            roles: [Role.Staff],
            invitedBy: new UserId(Guid.NewGuid()),
            now: InvitedAt,
            canManageSystemRoles: false
        );

    [Fact]
    public void should_reject_a_resend_within_a_minute_of_the_invitation()
    {
        var invitation = CreateInvitation();

        var error = Assert.Throws<ValidationException>(() => invitation.Resend(InvitedAt.AddSeconds(30)));

        Assert.Equal(InvitationErrorCodes.InvitationSentRecently, error.Code);
    }

    [Fact]
    public void should_resend_after_a_minute_and_record_when_it_was_sent()
    {
        var invitation = CreateInvitation();
        var resentAt = InvitedAt.AddMinutes(1);

        invitation.Resend(resentAt);

        Assert.Equal(resentAt, invitation.LastSentAt);
    }

    [Fact]
    public void should_measure_the_cooldown_from_the_last_resend()
    {
        var invitation = CreateInvitation();
        invitation.Resend(InvitedAt.AddMinutes(5));

        Assert.Throws<ValidationException>(() => invitation.Resend(InvitedAt.AddMinutes(5).AddSeconds(59)));
    }

    [Fact]
    public void should_renew_an_expired_invitation()
    {
        var invitation = CreateInvitation();
        var resentAt = invitation.ExpiresAt.AddDays(1);

        invitation.Resend(resentAt);

        Assert.Equal(resentAt.AddDays(7), invitation.ExpiresAt);
    }
}
