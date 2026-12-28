using AppointMe.Organizations.Database;
using AppointMe.Organizations.Invitations.Database;

namespace AppointMe.Organizations.Invitations.GetPendingInvitations;

public sealed class GetPendingInvitationsQueryHandler(OrganizationsDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<GetPendingInvitationsResponse> HandleAsync(
        GetPendingInvitationsQuery query,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        if (identity is not UserIdentity user)
        {
            return new GetPendingInvitationsResponse { Invitations = [] };
        }

        var invitations = await dbContext
            .Invitations.AsNoTracking()
            .PendingFor(user.Email, timeProvider.GetUtcNow())
            .Join(
                dbContext.Companies,
                invitation => invitation.CompanyId,
                company => company.Id,
                (invitation, company) =>
                    new PendingInvitationDto
                    {
                        Id = invitation.Id.Value,
                        CompanyId = invitation.CompanyId.Value,
                        CompanyName = company.Name.Value,
                        Roles = invitation.Roles,
                        ExpiresAt = invitation.ExpiresAt,
                    }
            )
            .ToListAsync(cancellationToken);

        return new GetPendingInvitationsResponse { Invitations = invitations };
    }
}
