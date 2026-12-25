namespace AppointMe.Organizations.Settings.Permissions.Database;

internal static class CompanyPermissionPolicyQueries
{
    extension(IQueryable<CompanyPermissionPolicy> policies)
    {
        public async Task<CompanyPermissionPolicy> LoadAsync(CompanyId companyId, CancellationToken cancellationToken)
        {
            var policy = await policies
                .Include(policy => policy.Overrides)
                .SingleOrDefaultAsync(policy => policy.CompanyId == companyId, cancellationToken);

            return policy ?? throw new NotFoundException($"Company with id='{companyId.Value}' not found");
        }
    }
}
