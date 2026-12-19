using System.Security.Claims;
using AppointMe.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Hangfire;

public sealed class HangfireDashboardAccess(IOptions<DemoOptions> demoOptions, IHostEnvironment environment)
{
    private readonly string? _publicDemoEmail =
        demoOptions.Value is { Enabled: true, User: { } user } && !environment.IsDevelopment()
            ? user.Email
            : null;

    public bool IsReadOnly(ClaimsPrincipal user)
    {
        if (_publicDemoEmail is null)
        {
            return false;
        }

        var email = user.FindFirst(ClaimTypes.Email)?.Value ?? user.FindFirst("email")?.Value;
        return email is null || string.Equals(email, _publicDemoEmail, StringComparison.OrdinalIgnoreCase);
    }
}
