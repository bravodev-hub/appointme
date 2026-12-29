using System.Text.Json;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Identifiers;

namespace AppointMe.Shared.Tests.Identifiers;

public class ResourceIdTests
{
    // Test cases of the TypeID specification: https://github.com/jetify-com/typeid/tree/main/spec
    public static TheoryData<string, string> ValidIds =>
        new()
        {
            { "prefix_00000000000000000000000000", "00000000-0000-0000-0000-000000000000" },
            { "prefix_00000000000000000000000001", "00000000-0000-0000-0000-000000000001" },
            { "prefix_0000000000000000000000000a", "00000000-0000-0000-0000-00000000000a" },
            { "prefix_0000000000000000000000000g", "00000000-0000-0000-0000-000000000010" },
            { "prefix_00000000000000000000000010", "00000000-0000-0000-0000-000000000020" },
            { "prefix_7zzzzzzzzzzzzzzzzzzzzzzzzz", "ffffffff-ffff-ffff-ffff-ffffffffffff" },
            { "prefix_0123456789abcdefghjkmnpqrs", "0110c853-1d09-52d8-d73e-1194e95b5f19" },
            { "prefix_01h455vb4pex5vsknk084sn02q", "01890a5d-ac96-774b-bcce-b302099a8057" },
        };

    public static TheoryData<string> InvalidIds =>
        [
            "",
            "_",
            "prefix_",
            "PREFIX_00000000000000000000000000",
            "  prefix_00000000000000000000000000",
            "_00000000000000000000000000",
            "00000000000000000000000000",
            "_prefix_00000000000000000000000000",
            "prefix__00000000000000000000000000",
            "prefix_1234567890123456789012345",
            "prefix_123456789012345678901234567",
            "prefix_1234567890123456789012345 ",
            "prefix_0123456789ABCDEFGHJKMNPQRS",
            "prefix_123456789-123456789-123456",
            "prefix_ooooooiiiiiiuuuuuuulllllll",
            "prefix_i23456789ol23456789oi23456",
            "prefix_123456789-0123456789-0123456",
            "prefix_8zzzzzzzzzzzzzzzzzzzzzzzzz",
            "other_01h455vb4pex5vsknk084sn02q",
            "01890a5d-ac96-774b-bcce-b302099a8057",
        ];

    [Theory]
    [MemberData(nameof(ValidIds))]
    public void should_write_the_prefix_and_the_encoded_guid(string text, string value)
    {
        ResourceId<TestId> id = new TestId(Guid.Parse(value));

        Assert.Equal(text, id.ToString());
    }

    [Theory]
    [MemberData(nameof(ValidIds))]
    public void should_read_what_it_writes(string text, string value)
    {
        Assert.True(ResourceId<TestId>.TryParse(text, out var id));
        Assert.Equal(new TestId(Guid.Parse(value)), id.Value);
    }

    [Theory]
    [MemberData(nameof(InvalidIds))]
    public void should_refuse_any_other_text(string text)
    {
        Assert.False(ResourceId<TestId>.TryParse(text, out _));
    }

    [Fact]
    public void should_be_text_in_json()
    {
        var body = new Body { Id = new TestId(Guid.Parse("01890a5d-ac96-774b-bcce-b302099a8057")) };

        var json = JsonSerializer.Serialize(body);

        Assert.Equal("""{"Id":"prefix_01h455vb4pex5vsknk084sn02q"}""", json);
        Assert.Equal(body, JsonSerializer.Deserialize<Body>(json));
    }

    [Theory]
    [InlineData("""{"Id":"other_01h455vb4pex5vsknk084sn02q"}""")]
    [InlineData("""{"Id":null}""")]
    [InlineData("""{"Id":1}""")]
    public void should_refuse_any_other_json(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Body>(json));
    }

    private readonly record struct TestId(Guid Value) : IId
    {
        public static string Prefix => "prefix";
    }

    private sealed record Body
    {
        public required ResourceId<TestId> Id { get; init; }
    }
}
