using System.Reflection;
using AppointMe.Api.Wolverine;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Endpoints;
using Microsoft.Extensions.Hosting;
using Wolverine.Configuration;
using IEnvelopeRule = Wolverine.IEnvelopeRule;
using MessageBusExtensions = AppointMe.Shared.Companies.MessageBusExtensions;

namespace AppointMe.Architecture.Tests.Slices;

public class MessagingTests
{
    private static readonly (Type DeclaringType, string Method)[] WaysToActAsTheSystem =
    [
        (typeof(MessageBusExtensions), nameof(MessageBusExtensions.InvokeAsSystem)),
        (typeof(MessageBusExtensions), nameof(MessageBusExtensions.InvokeAsSystemWithoutCompany)),
        (typeof(MessageBusExtensions), nameof(MessageBusExtensions.BroadcastAsSystem)),
        (typeof(CascadingMessageExtensions), nameof(CascadingMessageExtensions.AsSystem)),
    ];

    private static IEnumerable<Type> Endpoints =>
        Solution.Types.Where(type => type.IsClass && typeof(IEndpoint).IsAssignableFrom(type));

    private static HashSet<string> Events { get; } =
    [
        .. Solution
            .Types.Where(type =>
                type is { IsInterface: false, IsAbstract: false } && type.IsAssignableTo(typeof(IDomainEvent))
            )
            .Select(type => type.FullName!),
    ];

    private static IEnumerable<Type> CallersOf((Type DeclaringType, string Method) way) =>
        Solution
            .Types.Except([typeof(MessageBusExtensions), typeof(CascadingMessageExtensions)])
            .Where(type => type.Calls(way.DeclaringType, way.Method));

    private static bool RunsWithoutUser(Type type) =>
        type.HasNameEnding("Job")
        || type.IsAssignableTo(typeof(IHostedService))
        || type == typeof(WolverineHostBuilderExtensions)
        || ReceivesOnlyEvents(type);

    /// <summary>A user can send the command that reaches a handler or starts a saga, but not an event.</summary>
    private static bool ReceivesOnlyEvents(Type type)
    {
        Type[] messages =
        [
            .. type.GetMethods(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly
                )
                .Where(method => !method.IsSpecialName && method.GetParameters().Length > 0)
                .Select(method => method.GetParameters()[0].ParameterType),
        ];

        return messages.Length > 0 && messages.All(message => message.IsAssignableTo(typeof(IDomainEvent)));
    }

    [Fact]
    public void should_find_code_that_acts_as_the_system()
    {
        // Not each of the ways: which of them are used depends on the modules that the solution has.
        Assert.NotEmpty(WaysToActAsTheSystem.SelectMany(CallersOf));
    }

    [Fact]
    public void should_act_as_the_system_only_in_code_without_a_user()
    {
        var violations = WaysToActAsTheSystem
            .SelectMany(CallersOf)
            .Where(type => !RunsWithoutUser(type))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "Only a job, a hosted service, a handler or saga that receives nothing but events, or the line that publishes "
                + "the events of the aggregates sends a message as the system. Anything else can run for a user, who would get "
                + "the system's rights:"
        );
    }

    [Fact]
    public void should_not_send_events_from_endpoints()
    {
        var violations = Endpoints
            .SelectMany(endpoint =>
                endpoint
                    .Dependencies.Where(dependency => Events.Contains(dependency.Target.FullName))
                    .Select(dependency => $"{endpoint.FullName} → {dependency.Target.FullName}")
            )
            .Distinct();

        Rule.HasNoViolations(violations, "An endpoint does not send an event; an aggregate raises it:");
    }

    [Fact]
    public void should_register_every_handler_policy_and_envelope_rule()
    {
        var registered = typeof(WolverineHostBuilderExtensions)
            .Dependencies.Select(dependency => dependency.Target.FullName)
            .ToHashSet();

        var violations = Solution
            .Types.Where(type =>
                type.IsAssignableTo(typeof(IHandlerPolicy)) || type.IsAssignableTo(typeof(IEnvelopeRule))
            )
            .Select(type => type.FullName!)
            .Where(type => !registered.Contains(type));

        Rule.HasNoViolations(
            violations,
            "A handler policy or an envelope rule does nothing until AddWolverine registers it:"
        );
    }
}
