using AppointMe.Api.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Tests.DataProtection;

public class DataProtectionExtensionsTests
{
    private const string BlobUri = "https://storage.example/data-protection-keys/key-ring.xml";
    private const string KeyUri = "https://vault.example/keys/data-protection";

    [Fact]
    public void should_store_the_keys_encrypted_when_storage_is_configured()
    {
        var options = KeyManagementOptions(("DataProtection:BlobUri", BlobUri), ("DataProtection:KeyUri", KeyUri));

        Assert.NotNull(options.XmlRepository);
        Assert.NotNull(options.XmlEncryptor);
    }

    [Fact]
    public void should_refuse_to_store_the_keys_unencrypted()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            KeyManagementOptions(("DataProtection:BlobUri", BlobUri))
        );

        Assert.Contains("DataProtection:KeyUri", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void should_leave_the_storage_to_aspnet_when_none_is_configured()
    {
        Assert.Null(KeyManagementOptions().XmlRepository);
    }

    private static KeyManagementOptions KeyManagementOptions(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, string? (setting) => setting.Value))
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddAppointMeDataProtection(configuration)
            .BuildServiceProvider()
            .GetRequiredService<IOptions<KeyManagementOptions>>()
            .Value;
    }
}
