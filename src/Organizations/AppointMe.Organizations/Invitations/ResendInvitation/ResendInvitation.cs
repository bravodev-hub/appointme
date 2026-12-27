using AppointMe.Organizations.Contracts.Invitations.Events;

namespace AppointMe.Organizations.Invitations.ResendInvitation;

public static class ResendInvitation
{
    // Each resend emails the invitee, so one address can't be sent a stream of them.
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    extension(EmployeeInvitation invitation)
    {
        public void Resend(DateTimeOffset now)
        {
            if (invitation.Status != InvitationStatus.Pending)
            {
                throw new ValidationException("Invitation is not pending.");
            }

            if (invitation.ExpiresAt < now)
            {
                throw new ValidationException("Invitation has expired.");
            }

            if (now - invitation.LastSentAt < Cooldown)
            {
                throw new ValidationException(
                    "The invitation was sent less than a minute ago. Try again later.",
                    code: InvitationErrorCodes.InvitationSentRecently
                );
            }

            invitation.LastSentAt = now;
            invitation.Raise(
                new EmployeeInvitationResent(invitation.Id.Value, invitation.CompanyId.Value, invitation.Email.Value)
            );
        }
    }
}
