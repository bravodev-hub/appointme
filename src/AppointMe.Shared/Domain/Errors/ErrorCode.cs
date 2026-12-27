using System.Text.Json.Serialization;

namespace AppointMe.Shared.Domain.Errors;

/// <summary>
/// A fixed name for an error, for a caller that reacts to this one in particular.
/// </summary>
[JsonConverter(typeof(ErrorCodeJsonConverter))]
public sealed record ErrorCode(string Value);
