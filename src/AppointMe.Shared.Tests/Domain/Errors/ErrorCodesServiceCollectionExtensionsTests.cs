using AppointMe.Shared.Authorization.Roles;
using Microsoft.Extensions.DependencyInjection;

namespace AppointMe.Shared.Tests.Domain.Errors;

public class ErrorCodesServiceCollectionExtensionsTests
{
    [Fact]
    public void should_find_the_codes_of_an_assembly()
    {
        using var services = new ServiceCollection()
            .AddErrorCodes(typeof(RoleErrorCodes).Assembly)
            .BuildServiceProvider();

        Assert.Contains(RoleErrorCodes.UnknownRole, services.GetServices<ErrorCode>());
    }
}
