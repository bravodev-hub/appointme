using System.Security.Claims;
using AppointMe.Api.Authentication.EntraExternalId;

namespace AppointMe.Api.Tests.Authentication.EntraExternalId;

public class EntraExternalIdClaimsTransformerTests
{
    [Fact]
    public async Task should_treat_email_as_verified()
    {
        var principal = await Transform(new Claim("email", "jane@example.com"));

        Assert.Equal("jane@example.com", principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.True(principal.HasClaim("email_verified", "true"));
    }

    [Fact]
    public async Task should_keep_what_the_token_says_about_the_email()
    {
        var principal = await Transform(
            new Claim("email", "jane@example.com"),
            new Claim("email_verified", "false"));

        Assert.False(principal.HasClaim("email_verified", "true"));
    }

    [Fact]
    public async Task should_not_use_login_name_as_email()
    {
        var principal = await Transform(new Claim("preferred_username", "jane@example.com"));

        Assert.False(principal.HasClaim(claim => claim.Type == ClaimTypes.Email));
    }

    private static Task<ClaimsPrincipal> Transform(params Claim[] claims)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "TestAuth"));
        return new EntraExternalIdClaimsTransformer().TransformAsync(principal);
    }
}
