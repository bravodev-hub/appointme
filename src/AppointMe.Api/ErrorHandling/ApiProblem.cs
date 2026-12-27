using System.Text.Json.Serialization;
using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Api.ErrorHandling;

/// <summary>
/// What the API answers when a request fails.
/// </summary>
public sealed class ApiProblem : ProblemDetails
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ErrorCode? Code { get; init; }
}
