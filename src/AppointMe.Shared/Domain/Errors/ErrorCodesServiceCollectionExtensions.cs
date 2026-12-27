using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace AppointMe.Shared.Domain.Errors;

public static class ErrorCodesServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddErrorCodes(Assembly assembly)
        {
            var errorCodes = assembly
                .GetTypes()
                .Where(type => type.Name.EndsWith("ErrorCodes", StringComparison.Ordinal))
                .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
                .Where(field => field.FieldType == typeof(ErrorCode))
                .Select(field => (ErrorCode)field.GetValue(null)!);

            foreach (var errorCode in errorCodes)
            {
                services.AddSingleton(errorCode);
            }

            return services;
        }
    }
}
