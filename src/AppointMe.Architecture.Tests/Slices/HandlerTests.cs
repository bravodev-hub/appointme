using System.Reflection;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Endpoints;
using Wolverine;

namespace AppointMe.Architecture.Tests.Slices;

using Identity = AppointMe.Shared.Authentication.Identity;

public class HandlerTests
{
    private static readonly string[] HandlerMethodNames = ["Handle", "HandleAsync", "Consume", "ConsumeAsync"];
    private static readonly string[] MessageSuffixes = ["CommandHandler", "QueryHandler"];
    private static readonly string[] HandlerSuffixes = [.. MessageSuffixes, "EventHandler"];

    private static readonly Type[] ParametersAfterTheMessage =
    [
        typeof(CompanyId),
        typeof(Principal),
        typeof(Identity),
        typeof(CancellationToken),
    ];

    private static IEnumerable<Type> Handlers =>
        Solution
            .Types.Where(type => type.IsClass && type.HasNameEnding("Handler"))
            .Where(type => HandlerMethods(type).Any());

    private static IEnumerable<MethodInfo> HandlerMethods(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => HandlerMethodNames.Contains(method.Name));

    private static bool IsAsynchronous(MethodInfo method)
    {
        var returnType = method.ReturnType.IsGenericType
            ? method.ReturnType.GetGenericTypeDefinition()
            : method.ReturnType;

        return returnType == typeof(Task)
            || returnType == typeof(Task<>)
            || returnType == typeof(ValueTask)
            || returnType == typeof(ValueTask<>);
    }

    /// <summary>The type itself, and what it wraps: an event in a task, a tuple or a list.</summary>
    private static IEnumerable<Type> TypesIn(Type type) =>
        [
            type,
            .. type.GetGenericArguments().SelectMany(TypesIn),
            .. type.IsArray ? TypesIn(type.GetElementType()!) : [],
        ];

    private static IEnumerable<Type> EndpointsThatSendAMessage =>
        Solution
            .Types.Where(type => type.IsClass && typeof(IEndpoint).IsAssignableFrom(type))
            .Where(type => DependencyNames(type).Contains(typeof(IMessageBus).FullName));

    private static IEnumerable<string> DependencyNames(Type type) =>
        type.Dependencies.Select(dependency => dependency.Target.FullName);

    private static IEnumerable<Type> HandlersBehind(Type endpoint)
    {
        var messages = DependencyNames(endpoint).ToHashSet();

        return Handlers.Where(handler =>
            HandlerMethods(handler).Any(method => messages.Contains(method.GetParameters()[0].ParameterType.FullName!))
        );
    }

    private static bool HasParametersInOrder(MethodInfo method)
    {
        var positions = method
            .GetParameters()
            .Skip(1)
            .Select(parameter => Array.IndexOf(ParametersAfterTheMessage, parameter.ParameterType))
            .ToArray();

        return positions.SequenceEqual(positions.Order());
    }

    private static string SliceOf(Type handler) => handler.Name[..^MessageSuffixes.First(handler.HasNameEnding).Length];

    private static bool ChecksWhatTheCallerMayDo(Type handler) =>
        handler.Calls(typeof(PrincipalAuthorizationExtensions), nameof(PrincipalAuthorizationExtensions.Require))
        || DependencyNames(handler).Contains(typeof(MemberPrincipal).FullName);

    [Fact]
    public void should_find_handlers()
    {
        Assert.NotEmpty(Handlers);
    }

    [Fact]
    public void should_receive_a_message_that_the_endpoint_creates_itself()
    {
        var violations = EndpointsThatSendAMessage
            .Where(endpoint => !HandlersBehind(endpoint).Any())
            .Select(endpoint => endpoint.FullName!);

        Rule.HasNoViolations(
            violations,
            "An endpoint creates its command or query itself, not in a method of the request, so that it shows what it "
                + "sends. The permission rule also finds the handler this way:"
        );
    }

    [Fact]
    public void should_check_a_permission_behind_an_endpoint_that_needs_a_company()
    {
        var violations = EndpointsThatSendAMessage
            .Where(endpoint =>
                !endpoint.Calls(typeof(WithoutCompanyExtensions), nameof(WithoutCompanyExtensions.WithoutCompany))
            )
            .SelectMany(HandlersBehind)
            .Where(handler => !ChecksWhatTheCallerMayDo(handler))
            .Select(handler => handler.FullName!);

        Rule.HasNoViolations(
            violations,
            "Every member of the company can call this handler, whatever their role. It calls "
                + "`principal.Require(permission)`, or reads the `MemberPrincipal` itself:"
        );
    }

    [Fact]
    public void should_have_the_EventHandler_suffix_when_handling_an_event()
    {
        var violations = Handlers
            .Where(type => !type.HasNameEnding("EventHandler"))
            .Where(type =>
                HandlerMethods(type)
                    .Any(method => method.GetParameters()[0].ParameterType.IsAssignableTo(typeof(IDomainEvent)))
            )
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "The handler of an event is named after it, with the suffix EventHandler:");
    }

    [Fact]
    public void should_have_a_handler_method()
    {
        var violations = Solution
            .ModuleTypes.Where(type => type.IsClass && HandlerSuffixes.Any(type.HasNameEnding))
            .Where(type => !HandlerMethods(type).Any())
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "A command, query or event handler needs a public HandleAsync (or Handle) method, or Wolverine skips it:"
        );
    }

    [Fact]
    public void should_be_sealed()
    {
        var violations = Handlers.Where(type => !type.IsSealed).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "A message handler is sealed:");
    }

    [Fact]
    public void should_name_asynchronous_methods_HandleAsync()
    {
        var violations = Handlers
            .SelectMany(HandlerMethods)
            .Where(IsAsynchronous)
            .Where(method => method.Name != "HandleAsync")
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}");

        Rule.HasNoViolations(violations, "A handler method that returns a Task or ValueTask is named HandleAsync:");
    }

    [Fact]
    public void should_name_synchronous_methods_Handle()
    {
        var violations = Handlers
            .SelectMany(HandlerMethods)
            .Where(method => !IsAsynchronous(method))
            .Where(method => method.Name != "Handle")
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}");

        Rule.HasNoViolations(violations, "A synchronous handler method is named Handle:");
    }

    [Fact]
    public void should_not_return_events()
    {
        var violations = Handlers
            .SelectMany(HandlerMethods)
            .Where(method => TypesIn(method.ReturnType).Any(type => type.IsAssignableTo(typeof(IDomainEvent))))
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}");

        Rule.HasNoViolations(
            violations,
            "A handler does not return an event. An aggregate raises it, and only a raised event is sent as the system:"
        );
    }

    [Fact]
    public void should_take_their_parameters_in_the_same_order()
    {
        var violations = Handlers
            .SelectMany(HandlerMethods)
            .Where(method => !HasParametersInOrder(method))
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}");

        Rule.HasNoViolations(
            violations,
            "The parameters of a handler are the message, `CompanyId`, `Principal`, `Identity` and `CancellationToken`, in "
                + "this order, without those it doesn't need:"
        );
    }

    [Fact]
    public void should_live_in_a_slice_named_after_their_message()
    {
        var violations = Solution
            .ModuleTypes.Where(type => type.IsClass && MessageSuffixes.Any(type.HasNameEnding))
            .Where(type => !type.Namespace!.EndsWith("." + SliceOf(type), StringComparison.Ordinal))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "The folder of a slice is named after its action: `RegisterCustomerCommandHandler` is in `RegisterCustomer`:"
        );
    }

    [Fact]
    public void should_live_in_a_slice_not_in_a_handlers_folder()
    {
        var violations = Solution
            .ModuleTypes.Where(type =>
                type.HasNamespaceSegment("Handlers", "EventHandlers", "CommandHandlers", "QueryHandlers")
            )
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "A handler lives in the slice whose operation it performs, not in a folder that groups handlers:"
        );
    }
}
