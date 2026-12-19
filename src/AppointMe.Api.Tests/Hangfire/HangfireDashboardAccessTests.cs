using System.Security.Claims;
using AppointMe.Api.Hangfire;
using AppointMe.Shared.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Tests.Hangfire;

public class HangfireDashboardAccessTests
{
    private const string DemoEmail = "demo@appointme.dev";

    private static readonly DemoOptions DemoEnabled = new()
    {
        Enabled = true,
        User = new DemoUserOptions { Email = DemoEmail, Password = "irrelevant" },
    };

    private static HangfireDashboardAccess Access(DemoOptions demo, string environment = "Devtest") =>
        new(Options.Create(demo), new HostEnvironment(environment));

    private static ClaimsPrincipal SignedInAs(params Claim[] claims) => new(new ClaimsIdentity(claims, "Cookies"));

    [Fact]
    public void should_make_the_dashboard_read_only_for_the_demo_account_when_demo_mode_is_deployed()
    {
        var user = SignedInAs(new Claim(ClaimTypes.Email, "Demo@AppointMe.dev"));

        Assert.True(Access(DemoEnabled).IsReadOnly(user));
    }

    [Fact]
    public void should_keep_full_control_for_the_demo_account_in_development()
    {
        var user = SignedInAs(new Claim(ClaimTypes.Email, DemoEmail));

        Assert.False(Access(DemoEnabled, Environments.Development).IsReadOnly(user));
    }

    [Fact]
    public void should_keep_full_control_for_everyone_when_demo_mode_is_off()
    {
        var user = SignedInAs(new Claim(ClaimTypes.Email, DemoEmail));

        Assert.False(Access(new DemoOptions { Enabled = false }).IsReadOnly(user));
    }

    [Fact]
    public void should_keep_full_control_for_other_super_admins()
    {
        var user = SignedInAs(new Claim(ClaimTypes.Email, "ops@appointme.dev"));

        Assert.False(Access(DemoEnabled).IsReadOnly(user));
    }

    [Fact]
    public void should_make_the_dashboard_read_only_when_the_session_has_no_email()
    {
        var user = SignedInAs(new Claim(ClaimTypes.NameIdentifier, "subject"));

        Assert.True(Access(DemoEnabled).IsReadOnly(user));
    }

    private sealed class HostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
