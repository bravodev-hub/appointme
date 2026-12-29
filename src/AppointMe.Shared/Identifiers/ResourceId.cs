using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using AppointMe.Shared.Domain;

namespace AppointMe.Shared.Identifiers;

/// <summary>
/// An id in the TypeID format (https://github.com/jetify-com/typeid): the prefix of its type and the encoded GUID.
/// </summary>
[JsonConverter(typeof(ResourceIdJsonConverter<>))]
public readonly record struct ResourceId<TId>(TId Value)
    where TId : struct, IId
{
    public static implicit operator ResourceId<TId>(TId id) => new(id);

    public static implicit operator TId(ResourceId<TId> id) => id.Value;

    [SuppressMessage(
        "Design",
        "CA1000:Do not declare static members on generic types",
        Justification = "ASP.NET Core binds a route or query parameter with the TryParse of its type."
    )]
    public static bool TryParse([NotNullWhen(returnValue: true)] string? text, out ResourceId<TId> id)
    {
        id = default;
        var start = $"{TId.Prefix}_";

        if (
            text is null
            || !text.StartsWith(start, StringComparison.Ordinal)
            || !Base32.TryDecode(text.AsSpan(start.Length), out var value)
        )
        {
            return false;
        }

        id = new TId { Value = value };
        return true;
    }

    public override string ToString() => $"{TId.Prefix}_{Base32.Encode(Value.Value)}";
}
