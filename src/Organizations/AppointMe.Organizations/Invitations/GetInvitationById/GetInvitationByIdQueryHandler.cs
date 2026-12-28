using AppointMe.Organizations.Database;
using AppointMe.Organizations.Employees;
using AppointMe.Organizations.Invitations.Database;

namespace AppointMe.Organizations.Invitations.GetInvitationById;

public sealed class GetInvitationByIdQueryHandler(OrganizationsDbContext dbContext)
{
    public async Task<InvitationDto> HandleAsync(
        GetInvitationByIdQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(EmployeePermissions.View);

        var invitation = await dbContext
            .Invitations.AsNoTracking()
            .LoadAsync(new EmployeeInvitationId(query.InvitationId), companyId, cancellationToken);

        return new InvitationDto
        {
            Id = invitation.Id.Value,
            Email = invitation.Email.Value,
            Roles = invitation.Roles,
            Status = invitation.Status,
            InvitedAt = invitation.InvitedAt,
            ExpiresAt = invitation.ExpiresAt,
        };
    }
}
