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
        Describe(schema, context.JsonTypeInfo.Type);

        // ASP.NET Core doesn't call a transformer for the cases of a union.
        foreach (var (unionCase, caseSchema) in context.JsonTypeInfo.UnionCases.Zip(schema.AnyOf ?? []))
        {
            Describe((OpenApiSchema)caseSchema, unionCase.CaseType);
        }

        return Task.CompletedTask;
    }

    private static void Describe(OpenApiSchema schema, Type type)
    {
        if (GetIdType(type) is { } idType)
        {
            var prefix = idType.GetProperty(nameof(IId.Prefix))!.GetValue(null);

            schema.Type = JsonSchemaType.String;
            schema.Pattern = $"^{prefix}_[0-7][0-9a-hjkmnp-tv-z]{{25}}$";
        }
    }

    private static Type? GetIdType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ResourceId<>)
            ? type.GenericTypeArguments[0]
            : null;
    }
}
