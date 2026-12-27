using System.Reflection;
using AppointMe.Shared.Domain;

namespace AppointMe.Architecture.Tests.Slices;

public class HandlerTests
{
    private static readonly string[] HandlerMethodNames = ["Handle", "HandleAsync", "Consume", "ConsumeAsync"];
    private static readonly string[] HandlerSuffixes = ["CommandHandler", "QueryHandler", "EventHandler"];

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

    [Fact]
    public void should_find_handlers()
    {
        Assert.NotEmpty(Handlers);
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
