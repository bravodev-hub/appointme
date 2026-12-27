using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace AppointMe.Api.Tests.Authentication.Keycloak;

public class RealmTests
{
    private static readonly IConfiguration Settings = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.Development.json")
        .Build();

    private static readonly JsonElement[] Clients =
    [
        .. JsonElement
            .Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appointme-realm.json")))
            .GetProperty("clients")
            .EnumerateArray(),
    ];

    [Theory]
    [InlineData("Authentication:Keycloak:FrontendClientId", "Authentication:Keycloak:FrontendClientSecret")]
    [InlineData("KeycloakAdmin:ClientId", "KeycloakAdmin:ClientSecret")]
    [InlineData("Demo:Keycloak:ClientId", "Demo:Keycloak:ClientSecret")]
    public void should_have_the_client_secret_of_the_development_settings(string clientId, string clientSecret)
    {
        var client = Clients.Single(client => client.GetProperty("clientId").GetString() == Settings[clientId]);

        Assert.False(client.GetProperty("publicClient").GetBoolean());
        Assert.Equal(Settings[clientSecret], client.GetProperty("secret").GetString());
    }

    [Fact]
    public void should_accept_passwords_only_from_the_demo_client()
    {
        var clients = Clients
            .Where(client => client.GetProperty("directAccessGrantsEnabled").GetBoolean())
            .Select(client => client.GetProperty("clientId").GetString());

        Assert.Equal([Settings["Demo:Keycloak:ClientId"]], clients);
    }

    [Fact]
    public void should_redirect_only_to_exact_addresses()
    {
        var addresses = Clients
            .SelectMany(client => client.GetProperty("redirectUris").EnumerateArray())
            .Select(address => address.GetString()!)
            .Where(address => address.StartsWith("https://", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(addresses);
        Assert.DoesNotContain(addresses, address => address.Contains('*'));
    }
}
