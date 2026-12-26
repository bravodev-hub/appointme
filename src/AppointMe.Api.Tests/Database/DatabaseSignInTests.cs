using Microsoft.Data.SqlClient;

namespace AppointMe.Api.Tests.Database;

public class DatabaseSignInTests
{
    // No code refers to the package that provides this, so nothing else would notice if it went missing.
    [Fact]
    public void should_support_a_managed_identity()
    {
        Assert.NotNull(SqlAuthenticationProvider.GetProvider(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity));
    }
}
