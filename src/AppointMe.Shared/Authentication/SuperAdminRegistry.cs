namespace AppointMe.Shared.Authentication;

public sealed class SuperAdminRegistry(IEnumerable<string> emails)
{
    private readonly HashSet<string> _emails = [with(StringComparer.OrdinalIgnoreCase), .. emails];

    public bool IsSuperAdmin(string? email) => email is not null && _emails.Contains(email);
}
