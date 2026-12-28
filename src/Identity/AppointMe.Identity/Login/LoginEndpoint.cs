using AppointMe.Shared.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AppointMe.Identity.Login;

internal sealed class LoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapGet("/login", Login)
            .WithName(nameof(Login))
            .AllowAnonymous()
            // It only redirects to the identity provider.
            .DisableRateLimiting();
    }

    internal static ChallengeHttpResult Login(
        [FromQuery] string? provider,
        IOptions<FrontendOptions> frontendOptions,
        [FromQuery] string returnUrl = "/"
    )
    {
        var redirectUri = new UriBuilder(frontendOptions.Value.BaseUrl);
        if (Uri.IsWellFormedUriString(returnUrl, UriKind.Relative))
        {
            // Only the path and the query are taken over, so the user always comes back to the app.
            var pathAndQuery = returnUrl.Split('?', 2);
            redirectUri.Path = pathAndQuery[0];
            redirectUri.Query = pathAndQuery.ElementAtOrDefault(1);
        }

        var properties = new AuthenticationProperties { RedirectUri = redirectUri.ToString() };

        if (!string.IsNullOrEmpty(provider))
        {
            properties.Items["provider"] = provider;
        }

        return TypedResults.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
    }
}
