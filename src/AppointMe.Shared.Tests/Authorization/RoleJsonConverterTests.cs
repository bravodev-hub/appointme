using System.Text.Json;
using AppointMe.Shared.Authorization.Roles;

namespace AppointMe.Shared.Tests.Authorization;

public class RoleJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new RoleJsonConverter() } };

    [Fact]
    public void should_read_a_role_by_its_name()
    {
        Assert.Equal([Role.Owner, Role.Staff], JsonSerializer.Deserialize<Role[]>("""["Owner", "Staff"]""", Options)!);
    }

    [Fact]
    public void should_refuse_an_unknown_name()
    {
        Assert.Throws<ValidationException>(() => JsonSerializer.Deserialize<Role[]>("""["Groomer"]""", Options));
    }

    [Fact]
    public void should_refuse_null()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Role[]>("[null]", Options));
    }
}
