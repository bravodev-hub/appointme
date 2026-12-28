namespace AppointMe.Identity.Logout;

public sealed record LogoutResponse
{
    public required string RedirectUrl { get; init; }
}
