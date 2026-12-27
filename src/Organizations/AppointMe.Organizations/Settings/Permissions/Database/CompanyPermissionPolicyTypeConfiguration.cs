using AppointMe.Organizations.Companies;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMe.Organizations.Settings.Permissions.Database;

/// <summary>A company has exactly one policy, so the policy shares the company's row and has no table of its own.</summary>
public sealed class CompanyPermissionPolicyTypeConfiguration : IEntityTypeConfiguration<CompanyPermissionPolicy>
{
    public void Configure(EntityTypeBuilder<CompanyPermissionPolicy> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(policy => policy.CompanyId);

        builder
            .Property(policy => policy.CompanyId)
            .HasColumnName("Id")
            .HasConversion(id => id.Value, value => new CompanyId(value))
            .HasColumnType("uniqueidentifier")
            .ValueGeneratedNever();

        // Required on both sides: every company row is also a policy.
        builder
            .HasOne<Company>()
            .WithOne()
            .HasForeignKey<CompanyPermissionPolicy>(policy => policy.CompanyId)
            .Metadata.IsRequiredDependent = true;

        builder
            .HasMany(policy => policy.Overrides)
            .WithOne()
            .HasForeignKey(permissionOverride => permissionOverride.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property<byte[]>("Version").HasColumnName("Version").IsRowVersion().IsRequired();
    }
}
