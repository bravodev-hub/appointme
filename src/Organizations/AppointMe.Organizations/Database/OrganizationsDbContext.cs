using AppointMe.Organizations.Companies;
using AppointMe.Organizations.Employees;
using AppointMe.Organizations.Employees.Database;
using AppointMe.Organizations.Invitations;
using AppointMe.Organizations.Invitations.Database;
using AppointMe.Organizations.Settings.Permissions;
using AppointMe.Organizations.Settings.Permissions.Database;

namespace AppointMe.Organizations.Database;

public sealed class OrganizationsDbContext(
    DbContextOptions<OrganizationsDbContext> options,
    IMessageContext messageContext
) : DbContext(options)
{
    public const string DefaultSchema = "organizations";

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeInvitation> Invitations => Set<EmployeeInvitation>();
    public DbSet<CompanyPermissionPolicy> PermissionPolicies => Set<CompanyPermissionPolicy>();
    public DbSet<RolePermissionOverride> RolePermissionOverrides => Set<RolePermissionOverride>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Role>().HaveConversion<RoleValueConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DefaultSchema);

        modelBuilder.ApplyConfigurationsFromAssembly(ModuleAssembly.Instance);

        modelBuilder
            .Entity<Employee>()
            .HasQueryFilter(EmployeeFilters.SoftDelete, employee => !employee.IsDeleted)
            .HasQueryFilter(EmployeeFilters.CompanyId, employee =>
                employee.CompanyId == messageContext.RequireCompanyId()
            );

        modelBuilder
            .Entity<EmployeeInvitation>()
            .HasQueryFilter(EmployeeInvitationFilters.CompanyId, invitation =>
                invitation.CompanyId == messageContext.RequireCompanyId()
            );

        modelBuilder
            .Entity<CompanyPermissionPolicy>()
            .HasQueryFilter(CompanyPermissionPolicyFilters.CompanyId, policy =>
                policy.CompanyId == messageContext.RequireCompanyId()
            );

        modelBuilder
            .Entity<RolePermissionOverride>()
            .HasQueryFilter(RolePermissionOverrideFilters.CompanyId, o =>
                o.CompanyId == messageContext.RequireCompanyId()
            );
    }
}
