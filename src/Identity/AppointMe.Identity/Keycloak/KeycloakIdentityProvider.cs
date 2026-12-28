using FS.Keycloak.RestApiClient.Api;
using FS.Keycloak.RestApiClient.Authentication.Client;
using FS.Keycloak.RestApiClient.Authentication.ClientFactory;
using FS.Keycloak.RestApiClient.Authentication.Flow;
using FS.Keycloak.RestApiClient.Client;
using FS.Keycloak.RestApiClient.Model;
using Microsoft.Extensions.Options;
using ApiClientFactory = FS.Keycloak.RestApiClient.ClientFactory.ApiClientFactory;

namespace AppointMe.Identity.Keycloak;

public sealed class KeycloakIdentityProvider(IOptions<KeycloakAdminOptions> adminOptions) : IIdentityProvider
{
    private const string RequiredActionVerifyEmail = "VERIFY_EMAIL";
    private const string RequiredActionUpdatePassword = "UPDATE_PASSWORD";

    public async Task<bool> TryCreateUserWithPasswordSetup(
        string email,
        PersonName? name,
        string redirectUri,
        CancellationToken cancellationToken
    )
    {
        var options = adminOptions.Value;
        using var httpClient = CreateHttpClient(options);
        using var usersApi = ApiClientFactory.Create<UsersApi>(httpClient);

        ApiResponse<object?> response;
        try
        {
            response = await usersApi.PostUsersWithHttpInfoAsync(
                options.Realm,
                new UserRepresentation
                {
                    Username = email,
                    Email = email,
                    FirstName = name?.FirstName,
                    LastName = name?.LastName,
                    EmailVerified = false,
                    Enabled = true,
                    RequiredActions = [RequiredActionVerifyEmail, RequiredActionUpdatePassword],
                },
                cancellationToken
            );
        }
        catch (ApiException ex) when (ex.ErrorCode == 409)
        {
            // Don't look the existing account up by email to return it: Keycloak's email search matches substrings,
            // and an account handed back here would be bound to an email its owner never proved they hold.
            return false;
        }

        await usersApi.PutUsersSendVerifyEmailByUserIdAsync(
            options.Realm,
            response.ExtractUserIdFromLocation(),
            options.ClientId,
            null,
            redirectUri: redirectUri,
            cancellationToken
        );

        return true;
    }

    public async Task InviteUser(string email, string redirectUri, CancellationToken cancellationToken)
    {
        var created = await TryCreateUserWithPasswordSetup(email, name: null, redirectUri, cancellationToken);
        if (created)
        {
            return;
        }

        var options = adminOptions.Value;
        using var httpClient = CreateHttpClient(options);
        using var usersApi = ApiClientFactory.Create<UsersApi>(httpClient);

        // An earlier invitation can have created the account. Until its password is set, nobody can sign in to it,
        // so the email asks for the steps that are left.
        var user = await FindUser(usersApi, options.Realm, email, cancellationToken);
        if (user.RequiredActions?.Contains(RequiredActionUpdatePassword) == true)
        {
            await usersApi.PutUsersExecuteActionsEmailByUserIdAsync(
                options.Realm,
                user.Id,
                clientId: options.ClientId,
                redirectUri: redirectUri,
                requestBody: user.RequiredActions,
                cancellationToken: cancellationToken
            );
        }
    }

    public async Task ResendInvitationEmail(string email, string redirectUri, CancellationToken cancellationToken)
    {
        var options = adminOptions.Value;
        using var httpClient = CreateHttpClient(options);
        using var usersApi = ApiClientFactory.Create<UsersApi>(httpClient);

        var user = await FindUser(usersApi, options.Realm, email, cancellationToken);
        await usersApi.PutUsersSendVerifyEmailByUserIdAsync(
            options.Realm,
            user.Id,
            options.ClientId,
            null,
            redirectUri: redirectUri,
            cancellationToken
        );
    }

    private static async Task<UserRepresentation> FindUser(
        UsersApi usersApi,
        string realm,
        string email,
        CancellationToken cancellationToken
    )
    {
        var users = await usersApi.GetUsersAsync(
            realm,
            email: email,
            exact: true,
            cancellationToken: cancellationToken
        );
        return users.FirstOrDefault()
            ?? throw new InvalidOperationException($"No Keycloak user found for email '{email}'.");
    }

    private static AuthenticationHttpClient CreateHttpClient(KeycloakAdminOptions options)
    {
        return AuthenticationHttpClientFactory.Create(
            new ClientCredentialsFlow
            {
                KeycloakUrl = options.BaseUrl,
                Realm = options.Realm,
                ClientId = options.ClientId,
                ClientSecret = options.ClientSecret,
            }
        );
    }
}

file static class ApiResponseExtensions
{
    extension(ApiResponse<object?> response)
    {
        public string ExtractUserIdFromLocation()
        {
            var location = response.Headers["Location"].FirstOrDefault();
            return location?.Split('/').LastOrDefault() ?? throw new InvalidOperationException("Failed to get user id");
        }
    }
}
