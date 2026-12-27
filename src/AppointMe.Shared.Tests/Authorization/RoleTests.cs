using AppointMe.Shared.Authorization.Roles;

namespace AppointMe.Shared.Tests.Authorization;

public class RoleTests
{
    [Fact]
    public void should_return_canonical_SystemRole_when_creating_owner_by_name()
    {
        var role = Role.Create("Owner");

        Assert.IsType<SystemRole>(role);
        Assert.Same(Role.Owner, role);
    }

    [Theory]
    [InlineData("Manager")]
    [InlineData("Staff")]
    [InlineData("Receptionist")]
    public void should_return_canonical_built_in_when_creating_by_name(string name)
    {
        var role = Role.Create(name);

        Assert.Contains(role, Role.BuiltIn);
        Assert.IsNotType<SystemRole>(role);
        Assert.Equal(name, role.Name);
    }

    [Theory]
    [InlineData("CustomTenantRole")]
    [InlineData("owner")]
    [InlineData("")]
    public void should_refuse_an_unknown_name(string name)
    {
        var error = Assert.Throws<ValidationException>(() => Role.Create(name));

        Assert.Equal(RoleErrorCodes.UnknownRole, error.Code);
    }
}
