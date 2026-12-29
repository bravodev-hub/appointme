using System.Text.Json.Serialization.Metadata;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Identifiers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppointMe.Api.OpenApi;

/// <summary>Describes a <see cref="ResourceId{TId}"/> as text with the prefix of its id.</summary>
public sealed class ResourceIdSchemaTransformer : IOpenApiSchemaTransformer
{
    /// <summary>Names the schema after the id: <c>CustomerId</c>, not <c>ResourceIdOfCustomerId</c>.</summary>
    public static string? CreateSchemaReferenceId(JsonTypeInfo typeInfo) =>
        GetIdType(typeInfo.Type)?.Name ?? OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);

    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        if (GetIdType(context.JsonTypeInfo.Type) is { } idType)
        {
            var prefix = idType.GetProperty(nameof(IId.Prefix))!.GetValue(null);

            schema.Type = JsonSchemaType.String;
            schema.Pattern = $"^{prefix}_[0-7][0-9a-hjkmnp-tv-z]{{25}}$";
        }

        return Task.CompletedTask;
    }

    private static Type? GetIdType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ResourceId<>)
            ? type.GenericTypeArguments[0]
            : null;
    }
}
