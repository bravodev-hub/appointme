using AppointMe.Api.Authentication.DemoLogin;
using AppointMe.Shared.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Tests.Authentication.DemoLogin;

public class DemoLoginEndpointTests
{
    private readonly DefaultHttpContext _httpContext = new();
    private readonly StubDemoUserAuthenticator _authenticator = new();

    [Fact]
    public async Task should_keep_the_session_when_somebody_is_signed_in()
    {
        _httpContext.User = SignedInUser.WithEmail("anna@example.test");

        var result = await DemoLogin();

        Assert.Equal("https://app.example.test/", Assert.IsType<RedirectHttpResult>(result).Url);
        Assert.False(_authenticator.WasAsked);
    }

    [Fact]
    public async Task should_authenticate_the_demo_user_when_nobody_is_signed_in()
    {
        await DemoLogin();

        Assert.True(_authenticator.WasAsked);
    }

    private Task<IResult> DemoLogin() =>
        DemoLoginEndpoint.DemoLogin(
            _httpContext,
            Options.Create(
                new DemoOptions
                {
                    Enabled = true,
                    User = new DemoUserOptions { Email = "demo@example.test", Password = "irrelevant" },
                }
            ),
            Options.Create(new FrontendOptions { BaseUrl = new Uri("https://app.example.test") }),
            _authenticator,
            NullLogger<DemoLoginEndpoint>.Instance,
            TestContext.Current.CancellationToken
        );

    private sealed class StubDemoUserAuthenticator : IDemoUserAuthenticator
    {
        public bool WasAsked { get; private set; }

        public Task<string?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
        {
            WasAsked = true;
            return Task.FromResult<string?>(null);
        }
    }
}
