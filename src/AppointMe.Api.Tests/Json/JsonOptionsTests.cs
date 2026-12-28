using System.Text.Json;
using AppointMe.Api.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppointMe.Api.Tests.Json;

public class JsonOptionsTests
{
    [Fact]
    public void should_reject_null_for_a_property_that_is_not_nullable()
    {
        Assert.Throws<JsonException>(() => Read("""{ "names": null }"""));
    }

    [Fact]
    public void should_accept_null_for_a_nullable_property()
    {
        Assert.Null(Read("""{ "names": [], "note": null }""")!.Note);
    }

    private static Request? Read(string json)
    {
        var options = new ServiceCollection()
            .AddAppointMeJsonOptions()
            .BuildServiceProvider()
            .GetRequiredService<IOptions<JsonOptions>>();
        return JsonSerializer.Deserialize<Request>(json, options.Value.SerializerOptions);
    }

    private sealed record Request
    {
        public required IReadOnlyList<string> Names { get; init; }
        public string? Note { get; init; }
    }
}
