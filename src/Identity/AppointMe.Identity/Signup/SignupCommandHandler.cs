using AppointMe.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace AppointMe.Identity.Signup;

public sealed class SignupCommandHandler(
    IIdentityProvider identityProvider,
    IOptions<FrontendOptions> frontendOptions
)
{
    public async Task HandleAsync(SignupCommand command, CancellationToken cancellationToken)
    {
        var personName = PersonName.FromFullName(command.Name);
        var email = Email.Create(command.Email);

        var redirectUri = new UriBuilder(frontendOptions.Value.InvitationUrl)
        {
            Query = "returnUrl=/onboarding"
        }.Uri.ToString();

        var created = await identityProvider.TryCreateUserWithPasswordSetup(
            email: email.Value,
            name: personName,
            redirectUri: redirectUri,
            cancellationToken: cancellationToken
        );

        if (!created)
        {
            throw new ConflictException("This email is already registered.",
                code: SignupErrorCodes.EmailAlreadyExists);
        }
    }
}
