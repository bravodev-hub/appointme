using AppointMe.Shared.Configuration;

namespace AppointMe.Shared.Authentication;

public sealed class SuperAdminRegistry
{
    private readonly HashSet<string> _emails;

    public SuperAdminRegistry(IEnumerable<string> emails, DemoOptions demo)
    {
        _emails = [with(StringComparer.OrdinalIgnoreCase), .. emails];

        // The password of the demo account is public, so the account has no special rights outside of demo mode.
        if (demo is { Enabled: false, User: { } demoUser })
        {
            _emails.Remove(demoUser.Email);
        }
    }

    public bool IsSuperAdmin(string? email) => email is not null && _emails.Contains(email);
}
