using AppointMe.Shared.Endpoints;

namespace AppointMe.Architecture.Tests.Slices;

public class EndpointTests
{
    private static IEnumerable<Type> Endpoints => Solution.ModuleTypes
        .Where(type => type.IsClass && typeof(IEndpoint).IsAssignableFrom(type));

    [Fact]
    public void should_find_endpoints()
    {
        Assert.NotEmpty(Endpoints);
    }

    [Fact]
    public void should_be_internal()
    {
        var violations = Endpoints
            .Where(type => type.IsPublic)
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An endpoint is internal; only its route is public:");
    }

    [Fact]
    public void should_be_sealed()
    {
        var violations = Endpoints
            .Where(type => !type.IsSealed)
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An endpoint is sealed:");
    }

    [Fact]
    public void should_have_the_endpoint_suffix()
    {
        var violations = Endpoints
            .Where(type => !type.HasNameEnding("Endpoint"))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An IEndpoint implementation is named …Endpoint:");
    }

    [Fact]
    public void should_implement_IEndpoint_when_named_endpoint()
    {
        var violations = Solution.ModuleTypes
            .Where(type => type.IsClass && type.HasNameEnding("Endpoint"))
            .Where(type => !typeof(IEndpoint).IsAssignableFrom(type))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations,
            "A class named …Endpoint is not mapped unless it implements IEndpoint:");
    }
}
