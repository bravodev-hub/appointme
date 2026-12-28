using System.Text.Json.Nodes;
using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppointMe.Api.OpenApi;

public sealed class ErrorCodeSchemaTransformer(IEnumerable<ErrorCode> errorCodes) : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        if (context.JsonTypeInfo.Type != typeof(ErrorCode))
        {
            return Task.CompletedTask;
        }

        schema.Type = JsonSchemaType.String;
        schema.Enum =
        [
            .. errorCodes
                .Select(errorCode => errorCode.Value)
                .Order(StringComparer.Ordinal)
                .Select(JsonNode (value) => JsonValue.Create(value)),
        ];

        return Task.CompletedTask;
    }
}
