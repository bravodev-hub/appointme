using System.Net.Mime;
using AppointMe.Api.ErrorHandling;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AppointMe.Api.OpenApi;

// Any endpoint can fail, and the error handlers answer for all of them with the same body.
public class ApiProblemOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var schema = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        context.Document!.AddComponent(nameof(ApiProblem), schema);

        operation.Responses ??= [];
        operation.Responses["default"] = new OpenApiResponse
        {
            Description = "Error",
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                [MediaTypeNames.Application.ProblemJson] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchemaReference(nameof(ApiProblem), context.Document)
                }
            }
        };
    }
}
