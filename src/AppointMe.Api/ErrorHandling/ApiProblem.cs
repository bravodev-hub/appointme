using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Api.ErrorHandling;

/// <summary>
/// What the API answers when a request fails.
/// </summary>
public sealed class ApiProblem : ProblemDetails
{
    /// <summary>
    /// A fixed name for the error, for a caller that reacts to this one in particular. Most errors have none.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Code { get; init; }
}
