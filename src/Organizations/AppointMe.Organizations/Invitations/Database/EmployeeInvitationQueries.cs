namespace AppointMe.Organizations.Invitations.Database;

internal static class EmployeeInvitationQueries
{
    extension(IQueryable<EmployeeInvitation> employeeInvitations)
    {
        /// <summary>The invitations that someone can accept, whichever company they are from.</summary>
        public IQueryable<EmployeeInvitation> PendingFor(Email email, DateTimeOffset now)
        {
            return employeeInvitations
                .IgnoreQueryFilters([EmployeeInvitationFilters.CompanyId])
                .Where(invitation =>
                    invitation.Email == email
                    && invitation.Status == InvitationStatus.Pending
                    && invitation.ExpiresAt >= now
                );
        }

        public async Task<EmployeeInvitation> LoadAsync(
            EmployeeInvitationId id,
            CompanyId companyId,
            CancellationToken cancellationToken
        )
        {
            var invitation = await employeeInvitations.SingleOrDefaultAsync(
                invitation => invitation.Id == id && invitation.CompanyId == companyId,
                cancellationToken
            );

            return invitation ?? throw new NotFoundException("invitation", id.Value);
        }

        public async Task<EmployeeInvitation> LoadForRecipientAsync(
            EmployeeInvitationId id,
            Email email,
            CancellationToken cancellationToken
        )
        {
            var invitation = await employeeInvitations
                .IgnoreQueryFilters([EmployeeInvitationFilters.CompanyId])
                .SingleOrDefaultAsync(
                    invitation => invitation.Id == id && invitation.Email == email,
                    cancellationToken
                );

            return invitation ?? throw new NotFoundException("invitation", id.Value);
        }
    }
}
