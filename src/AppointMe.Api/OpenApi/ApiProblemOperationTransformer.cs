using System.Net.Mime;
using AppointMe.Api.ErrorHandling;
using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppointMe.Api.OpenApi;

// Any endpoint can fail, and the error handlers answer for all of them with the same body.
public sealed class ApiProblemOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        var schema = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        // GetOrCreateSchemaAsync writes the type of a property in place instead of as a reference.
        schema.Properties!["code"] = new OpenApiSchemaReference(nameof(ErrorCode), context.Document);
        // ASP.NET Core adds the id of the trace to every problem that it writes.
        schema.Properties["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String };
        context.Document!.AddComponent(nameof(ApiProblem), schema);

        operation.Responses ??= [];
        operation.Responses["default"] = new OpenApiResponse
        {
            Description = "Error",
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                [MediaTypeNames.Application.ProblemJson] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchemaReference(nameof(ApiProblem), context.Document),
                },
            },
        };
    }
}
