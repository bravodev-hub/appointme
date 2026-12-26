using Azure.Identity;
using Microsoft.AspNetCore.DataProtection;

namespace AppointMe.Api.DataProtection;

internal static class DataProtectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures data protection with a stable application name. With a <c>DataProtection</c> section, the keys are
        /// kept in the Azure blob <c>BlobUri</c> and encrypted with the Key Vault key <c>KeyUri</c>, and the app reaches
        /// both with its managed identity. Without it, ASP.NET Core picks its default place for the keys.
        /// </summary>
        public IServiceCollection AddAppointMeDataProtection(IConfiguration configuration)
        {
            var dataProtection = services.AddDataProtection().SetApplicationName("appointme");

            if (configuration.GetSection("DataProtection").Exists())
            {
                var blobUri = configuration.GetRequiredSection("DataProtection:BlobUri").Get<Uri>()!;
                var keyUri = configuration.GetRequiredSection("DataProtection:KeyUri").Get<Uri>()!;
                var credential = new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

                dataProtection
                    .PersistKeysToAzureBlobStorage(blobUri, credential)
                    .ProtectKeysWithAzureKeyVault(keyUri, credential);
            }

            return services;
        }
    }
}
