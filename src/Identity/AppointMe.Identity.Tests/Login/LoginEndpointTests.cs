using AppointMe.Identity.Login;
using AppointMe.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace AppointMe.Identity.Tests.Login;

public class LoginEndpointTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/customers")]
    [InlineData("/customers?page=3&search=Ann%20Lee")]
    public void should_return_to_the_address_the_user_came_from(string returnUrl)
    {
        Assert.Equal(returnUrl, RedirectUriFor(returnUrl).PathAndQuery);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("//evil.example/?page=1")]
    [InlineData("/\\evil.example")]
    [InlineData("?@evil.example")]
    [InlineData("@evil.example")]
    public void should_never_leave_the_app(string returnUrl)
    {
        Assert.Equal("app.example.com", RedirectUriFor(returnUrl).Host);
    }

    private static Uri RedirectUriFor(string returnUrl)
    {
        var options = Options.Create(new FrontendOptions { BaseUrl = new Uri("https://app.example.com") });

        return new Uri(LoginEndpoint.Login(provider: null, options, returnUrl).Properties!.RedirectUri!);
    }
}
