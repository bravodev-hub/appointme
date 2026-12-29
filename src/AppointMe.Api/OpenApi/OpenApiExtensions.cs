using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.OpenApi;

internal static class OpenApiExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeOpenApi()
        {
            services.AddOpenApi(options =>
            {
                options.CreateSchemaReferenceId = ResourceIdSchemaTransformer.CreateSchemaReferenceId;
                options.AddOperationTransformer<ApiProblemOperationTransformer>();
                options.AddOperationTransformer<CamelCaseQueryOperationTransformer>();
                options.AddSchemaTransformer<PermissionSchemaTransformer>();
                options.AddSchemaTransformer<RoleSchemaTransformer>();
                options.AddSchemaTransformer<ErrorCodeSchemaTransformer>();
                options.AddSchemaTransformer<ResourceIdSchemaTransformer>();
                options.AddDocumentTransformer(
                    async (document, context, cancellationToken) =>
                    {
                        var permissionSchema = await context.GetOrCreateSchemaAsync(
                            typeof(Permission),
                            null,
                            cancellationToken
                        );
                        document.AddComponent(nameof(Permission), permissionSchema);

                        var roleSchema = await context.GetOrCreateSchemaAsync(typeof(Role), null, cancellationToken);
                        document.AddComponent(nameof(Role), roleSchema);

                        var errorCodeSchema = await context.GetOrCreateSchemaAsync(
                            typeof(ErrorCode),
                            null,
                            cancellationToken
                        );
                        document.AddComponent(nameof(ErrorCode), errorCodeSchema);
                    }
                );
            });

            return services;
        }
    }
}
