using AppointMe.Shared.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace AppointMe.Identity.Logout;

internal sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPost("/logout", Logout).WithName(nameof(Logout)).RequireAuthorization();
    }

    private static async Task<Ok<LogoutResponse>> Logout(HttpContext context, IOptions<FrontendOptions> frontendOptions)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignOutAsync(
            OpenIdConnectDefaults.AuthenticationScheme,
            new AuthenticationProperties { RedirectUri = frontendOptions.Value.BaseUrl.ToString() }
        );

        // The OIDC handler redirects to the end-session endpoint; the SPA navigates there instead.
        var endSessionUrl = context.Response.Headers.Location.ToString();
        context.Response.Headers.Remove(HeaderNames.Location);
        return TypedResults.Ok(new LogoutResponse { RedirectUrl = endSessionUrl });
    }
}
