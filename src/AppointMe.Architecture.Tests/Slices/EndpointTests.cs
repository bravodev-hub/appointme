using System.Reflection;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Architecture.Tests.Slices;

public class EndpointTests
{
    private static IEnumerable<Type> Endpoints =>
        Solution.ModuleTypes.Where(type => type.IsClass && typeof(IEndpoint).IsAssignableFrom(type));

    private static IEnumerable<Type> Requests =>
        Solution.ModuleTypes.Where(type => type.HasNameEnding("Request") || type.HasNameEnding("RequestExtensions"));

    private static IEnumerable<Type> AnonymousEndpoints =>
        Solution
            .Types.Where(type => type.IsClass && typeof(IEndpoint).IsAssignableFrom(type))
            .Where(type =>
                type.Calls(
                    typeof(AuthorizationEndpointConventionBuilderExtensions),
                    nameof(AuthorizationEndpointConventionBuilderExtensions.AllowAnonymous)
                )
            );

    private static bool ValidatesInput(Type type) =>
        type.Dependencies.Any(dependency =>
            dependency.Target.FullName == typeof(ValidationException).FullName
            || (
                dependency.Target.Namespace.FullName == typeof(EmailFactory).Namespace
                && dependency.Target.Name.EndsWith("Factory", StringComparison.Ordinal)
            )
        );

    [Fact]
    public void should_find_endpoints()
    {
        Assert.NotEmpty(Endpoints);
    }

    [Fact]
    public void should_be_internal()
    {
        var violations = Endpoints.Where(type => type.IsPublic).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An endpoint is internal; only its route is public:");
    }

    [Fact]
    public void should_be_sealed()
    {
        var violations = Endpoints.Where(type => !type.IsSealed).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An endpoint is sealed:");
    }

    [Fact]
    public void should_have_the_endpoint_suffix()
    {
        var violations = Endpoints.Where(type => !type.HasNameEnding("Endpoint")).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An IEndpoint implementation is named …Endpoint:");
    }

    [Fact]
    public void should_implement_IEndpoint_when_named_endpoint()
    {
        var violations = Solution
            .ModuleTypes.Where(type => type.IsClass && type.HasNameEnding("Endpoint"))
            .Where(type => !typeof(IEndpoint).IsAssignableFrom(type))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "A class named …Endpoint is not mapped unless it implements IEndpoint:");
    }

    [Fact]
    public void should_live_in_a_slice_named_after_them()
    {
        var violations = Endpoints
            .Where(type => type.HasNameEnding("Endpoint"))
            .Where(type => !type.Namespace!.EndsWith("." + type.Name[..^"Endpoint".Length], StringComparison.Ordinal))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "The folder of a slice is named after its action: `RegisterCustomerEndpoint` is in `RegisterCustomer`:"
        );
    }

    [Fact]
    public void should_leave_validation_to_the_handler()
    {
        var violations = Endpoints.Concat(Requests).Where(ValidatesInput).Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "An endpoint copies the values of the request into the command or query. The handler creates the value objects "
                + "and rejects what is invalid, whoever sends the message:"
        );
    }

    [Fact]
    public void should_name_the_result_it_returns()
    {
        var violations = Endpoints
            .SelectMany(type =>
                type.GetMethods(
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                )
            )
            .Where(method => method.ReturnType == typeof(IResult) || method.ReturnType == typeof(Task<IResult>))
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}");

        Rule.HasNoViolations(
            violations,
            "The API contract describes an IResult as a 200, whatever the endpoint answers. Return the type itself, such as "
                + "NoContent or Created<T>, and Results<…> when there are several:"
        );
    }

    [Fact]
    public void should_find_anonymous_endpoints()
    {
        Assert.NotEmpty(AnonymousEndpoints);
    }

    [Fact]
    public void should_choose_a_rate_limit_when_anonymous()
    {
        var violations = AnonymousEndpoints
            .Where(type =>
                !type.Calls(
                    typeof(RateLimiterEndpointConventionBuilderExtensions),
                    nameof(RateLimiterEndpointConventionBuilderExtensions.RequireRateLimiting)
                )
            )
            .Where(type =>
                !type.Calls(typeof(ClientRateLimitExtensions), nameof(ClientRateLimitExtensions.RequireClientRateLimit))
            )
            .Where(type =>
                !type.Calls(
                    typeof(RateLimiterEndpointConventionBuilderExtensions),
                    nameof(RateLimiterEndpointConventionBuilderExtensions.DisableRateLimiting)
                )
            )
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "Anyone can call an anonymous endpoint, so it is limited with RequireClientRateLimit(…) or "
                + "RequireRateLimiting(policy), or says it needs no limit with DisableRateLimiting():"
        );
    }
}
