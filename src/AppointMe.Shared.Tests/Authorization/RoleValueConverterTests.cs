using AppointMe.Shared.Authorization.Roles;

namespace AppointMe.Shared.Tests.Authorization;

public class RoleValueConverterTests
{
    private readonly RoleValueConverter _converter = new();

    [Fact]
    public void should_read_a_stored_built_in_role_as_that_role()
    {
        Assert.Same(Role.Owner, _converter.ConvertFromProvider("Owner"));
    }

    [Fact]
    public void should_refuse_a_stored_role_that_is_not_built_in()
    {
        Assert.Throws<ValidationException>(() => _converter.ConvertFromProvider("Groomer"));
    }
}
