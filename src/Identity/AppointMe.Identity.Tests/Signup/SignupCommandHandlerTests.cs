using AppointMe.Identity.Signup;
using AppointMe.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace AppointMe.Identity.Tests.Signup;

public class SignupCommandHandlerTests
{
    private static readonly IOptions<FrontendOptions> Frontend = Options.Create(
        new FrontendOptions { BaseUrl = new Uri("https://app.example.test") }
    );

    [Fact]
    public async Task should_create_the_account_and_send_the_password_setup_to_onboarding()
    {
        var identityProvider = new FakeIdentityProvider(accountExists: false);
        var handler = new SignupCommandHandler(identityProvider, Frontend);

        await handler.HandleAsync(
            new SignupCommand { Name = "Jane Doe", Email = "jane@example.test" },
            TestContext.Current.CancellationToken
        );

        var created = Assert.Single(identityProvider.Created);
        Assert.Equal("jane@example.test", created.Email);
        Assert.Equal(PersonName.Create("Jane", "Doe"), created.Name);
        Assert.Equal("https://app.example.test/auth/login?returnUrl=/onboarding", created.RedirectUri);
    }

    [Fact]
    public async Task should_reject_an_email_the_identity_provider_already_has_an_account_for()
    {
        var handler = new SignupCommandHandler(new FakeIdentityProvider(accountExists: true), Frontend);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(
                new SignupCommand { Name = "Bob", Email = "bob@corp.example" },
                TestContext.Current.CancellationToken
            )
        );

        Assert.Equal(SignupErrorCodes.EmailAlreadyExists, exception.Code);
    }

    private sealed class FakeIdentityProvider(bool accountExists) : IIdentityProvider
    {
        public List<(string Email, PersonName? Name, string RedirectUri)> Created { get; } = [];

        public Task<bool> TryCreateUserWithPasswordSetup(
            string email,
            PersonName? name,
            string redirectUri,
            CancellationToken cancellationToken
        )
        {
            if (accountExists)
            {
                return Task.FromResult(false);
            }

            Created.Add((email, name, redirectUri));
            return Task.FromResult(true);
        }

        public Task InviteUser(string email, string redirectUri, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task ResendInvitationEmail(string email, string redirectUri, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
