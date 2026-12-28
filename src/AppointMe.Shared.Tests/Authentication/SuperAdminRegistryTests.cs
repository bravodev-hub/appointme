using AppointMe.Shared.Authentication;
using AppointMe.Shared.Configuration;

namespace AppointMe.Shared.Tests.Authentication;

public class SuperAdminRegistryTests
{
    [Fact]
    public void should_recognize_configured_super_admin_email()
    {
        var registry = new SuperAdminRegistry(["demo@appointme.dev"], new DemoOptions());

        Assert.True(registry.IsSuperAdmin("demo@appointme.dev"));
    }

    [Fact]
    public void should_match_email_case_insensitively()
    {
        var registry = new SuperAdminRegistry(["demo@appointme.dev"], new DemoOptions());

        Assert.True(registry.IsSuperAdmin("Demo@AppointMe.DEV"));
    }

    [Fact]
    public void should_reject_email_not_in_allowlist()
    {
        var registry = new SuperAdminRegistry(["demo@appointme.dev"], new DemoOptions());

        Assert.False(registry.IsSuperAdmin("someone-else@appointme.dev"));
    }

    [Fact]
    public void should_reject_null_email()
    {
        var registry = new SuperAdminRegistry(["demo@appointme.dev"], new DemoOptions());

        Assert.False(registry.IsSuperAdmin(null));
    }

    [Fact]
    public void should_deny_everyone_when_allowlist_is_empty()
    {
        var registry = new SuperAdminRegistry([], new DemoOptions());

        Assert.False(registry.IsSuperAdmin("demo@appointme.dev"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_admit_the_demo_account_only_in_demo_mode(bool demoMode)
    {
        var demo = new DemoOptions
        {
            Enabled = demoMode,
            User = new DemoUserOptions { Email = "demo@appointme.dev", Password = "irrelevant" },
        };
        var registry = new SuperAdminRegistry(["Demo@AppointMe.dev", "ops@appointme.dev"], demo);

        Assert.Equal(demoMode, registry.IsSuperAdmin("demo@appointme.dev"));
        Assert.True(registry.IsSuperAdmin("ops@appointme.dev"));
    }
}
