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

    /// <summary>
    /// The cause of an unexpected error, with its stack trace. It is only there in Development.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Exception { get; init; }
}
