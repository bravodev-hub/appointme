namespace AppointMe.Identity;

public interface IIdentityProvider
{
    Task<bool> TryCreateUserWithPasswordSetup(
        string email,
        PersonName? name,
        string redirectUri,
        CancellationToken cancellationToken
    );

    /// <summary>Sends the email to set up an account, also when an earlier invitation has already created it.</summary>
    Task InviteUser(string email, string redirectUri, CancellationToken cancellationToken);

    Task ResendInvitationEmail(string email, string redirectUri, CancellationToken cancellationToken);
}
