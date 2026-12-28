using AppointMe.Organizations.Database;
using AppointMe.Organizations.Employees;

namespace AppointMe.Organizations.Invitations.InviteEmployee;

public sealed class InviteEmployeeCommandHandler(OrganizationsDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<InviteEmployeeResponse> HandleAsync(
        InviteEmployeeCommand command,
        CompanyId companyId,
        Principal principal,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        principal.Require(EmployeePermissions.Invite);

        if (identity is not UserIdentity currentUser)
        {
            throw new AccessDeniedException("Only authenticated users can invite employees to a company.");
        }

        var email = Email.Create(command.Email);

        var isExistingEmployee = await dbContext.Employees.AnyAsync(
            employee => employee.CompanyId == companyId && employee.Email == email,
            cancellationToken
        );

        if (isExistingEmployee)
        {
            throw new ConflictException(
                "An employee with this email already exists in this company.",
                code: InvitationErrorCodes.EmployeeAlreadyExists
            );
        }

        var now = timeProvider.GetUtcNow();

        var pendingInvitation = await dbContext.Invitations.SingleOrDefaultAsync(
            invitation =>
                invitation.CompanyId == companyId
                && invitation.Email == email
                && invitation.Status == InvitationStatus.Pending,
            cancellationToken
        );

        if (pendingInvitation is not null && pendingInvitation.ExpiresAt >= now)
        {
            throw new ConflictException(
                "A pending invitation already exists for this email.",
                code: InvitationErrorCodes.InvitationAlreadyExists
            );
        }

        // An address can have only one pending invitation in a company, so the expired one makes room.
        pendingInvitation?.Expire();

        var invitation = EmployeeInvitation.Create(
            companyId: companyId,
            email: email,
            roles: command.Roles,
            invitedBy: currentUser.Id,
            now: now,
            canManageSystemRoles: principal.HasPermission(EmployeePermissions.ManageOwners)
        );

        dbContext.Invitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new InviteEmployeeResponse { Id = invitation.Id.Value };
    }
}
