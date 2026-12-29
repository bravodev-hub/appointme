using System.Text.Json;
using System.Text.Json.Serialization;
using AppointMe.Shared.Domain;

namespace AppointMe.Shared.Identifiers;

public sealed class ResourceIdJsonConverter<TId> : JsonConverter<ResourceId<TId>>
    where TId : struct, IId
{
    public override ResourceId<TId> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return ResourceId<TId>.TryParse(reader.GetString(), out var id)
            ? id
            : throw new JsonException($"An id that starts with '{TId.Prefix}_' expected.");
    }

    public override void Write(Utf8JsonWriter writer, ResourceId<TId> value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
