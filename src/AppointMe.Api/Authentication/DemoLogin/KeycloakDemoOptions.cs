using System.ComponentModel.DataAnnotations;

namespace AppointMe.Api.Authentication.DemoLogin;

/// <summary>
/// The Keycloak client of the demo login. It has its own, because it's the only one that may accept a password.
/// </summary>
internal sealed class KeycloakDemoOptions
{
    [Required]
    public required string ClientId { get; init; }

    [Required]
    public required string ClientSecret { get; init; }
}
