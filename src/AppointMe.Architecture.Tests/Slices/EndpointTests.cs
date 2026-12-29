using System.Collections;
using System.Reflection;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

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

    private const BindingFlags AnyMethod =
        BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The method that answers the request. Its name is the name of the operation in the API contract.</summary>
    private static IEnumerable<MethodInfo> Operations => Endpoints.Select(OperationOf).OfType<MethodInfo>();

    private static string SliceOf(Type endpoint) => endpoint.Name[..^"Endpoint".Length];

    private static MethodInfo? OperationOf(Type endpoint) => endpoint.GetMethod(SliceOf(endpoint), AnyMethod);

    /// <summary>What the operation answers: `Ok` and `NotFound` for a `Task` of `Results` of the two.</summary>
    private static IEnumerable<Type> AnswersOf(MethodInfo operation)
    {
        var answer = operation.ReturnType;
        if (answer.IsGenericType && answer.GetGenericTypeDefinition() == typeof(Task<>))
        {
            answer = answer.GetGenericArguments()[0];
        }

        return answer.IsGenericType && answer.IsAssignableTo(typeof(IResult))
            ? [answer, .. answer.GetGenericArguments()]
            : [answer];
    }

    private static bool IsEmptyOk(Type answer) =>
        answer == typeof(void) || answer == typeof(Task) || answer == typeof(ValueTask) || answer == typeof(Ok);

    private static bool IsList(Type answer) => answer != typeof(string) && answer.IsAssignableTo(typeof(IEnumerable));

    private static bool IsIdWithoutPrefix(ParameterInfo parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        return type == typeof(Guid) || type.IsAssignableTo(typeof(IId));
    }

    private static string Describe(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";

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
            .Where(type => !type.Namespace!.EndsWith("." + SliceOf(type), StringComparison.Ordinal))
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
            .SelectMany(type => type.GetMethods(AnyMethod))
            .Where(method => method.ReturnType == typeof(IResult) || method.ReturnType == typeof(Task<IResult>))
            .Select(Describe);

        Rule.HasNoViolations(
            violations,
            "The API contract describes an IResult as a 200, whatever the endpoint answers. Return the type itself, such as "
                + "NoContent or Created<T>, and Results<…> when there are several:"
        );
    }

    [Fact]
    public void should_have_a_method_named_after_the_slice()
    {
        var violations = Endpoints.Where(type => OperationOf(type) is null).Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "The method of an endpoint is named after its slice, because its name is the name of the operation in the API "
                + "contract: `GetCustomerByIdEndpoint.GetCustomerById`:"
        );
    }

    [Fact]
    public void should_answer_NoContent_when_there_is_nothing_to_return()
    {
        var violations = Operations.Where(method => AnswersOf(method).Any(IsEmptyOk)).Select(Describe);

        Rule.HasNoViolations(violations, "An answer without a body is a 204, so the endpoint returns NoContent:");
    }

    [Fact]
    public void should_return_a_list_inside_a_response()
    {
        var violations = Operations.Where(method => AnswersOf(method).Any(IsList)).Select(Describe);

        Rule.HasNoViolations(
            violations,
            "Nothing can be added next to a bare list without breaking its callers. Return a response with the list in a "
                + "property:"
        );
    }

    [Fact]
    public void should_take_ids_with_their_prefix()
    {
        var violations = Operations.Where(method => method.GetParameters().Any(IsIdWithoutPrefix)).Select(Describe);

        Rule.HasNoViolations(
            violations,
            "Callers write an id with its prefix, so an endpoint takes a `ResourceId<CustomerId>`:"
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
