using System.Reflection;
using System.Runtime.CompilerServices;
using AppointMe.Shared.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AppointMe.Architecture.Tests.Modules;

public class MethodTests
{
    private const BindingFlags Declared =
        BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.Instance
        | BindingFlags.Static
        | BindingFlags.DeclaredOnly;

    private static IEnumerable<MethodInfo> Methods =>
        Solution.Types.SelectMany(type => type.GetMethods(Declared)).Where(method => !method.Name.Contains('<'));

    private static IEnumerable<MethodInfo> LogMethods =>
        Methods.Where(method => method.GetCustomAttribute<LoggerMessageAttribute>() is not null);

    private static bool IsOurs(Type type) => Solution.Types.Contains(type);

    /// <summary>Another library chose the name: it declares the method, or the name is its convention.</summary>
    private static bool IsNamedByALibrary(MethodInfo method) =>
        method.Name is "HandleAsync" or "LoadAsync"
        || !IsOurs(method.GetBaseDefinition().DeclaringType!)
        || method.GetParameters() is [{ ParameterType: var first }, ..] && first == typeof(HttpContext)
        || method
            .DeclaringType!.GetInterfaces()
            .Where(type => !method.DeclaringType.IsInterface && !IsOurs(type))
            .Any(type => method.DeclaringType.GetInterfaceMap(type).TargetMethods.Contains(method));

    /// <summary>Next to the methods of that type, which has a synchronous and an asynchronous version of each.</summary>
    private static bool ExtendsATypeOfALibrary(MethodInfo method) =>
        method.IsDefined(typeof(ExtensionAttribute)) && !IsOurs(method.GetParameters()[0].ParameterType);

    /// <summary>It stands for `OpenAsync` of a connection, which also has `Open`.</summary>
    private static bool OpensAConnection(MethodInfo method) =>
        typeof(IDbConnectionFactory).IsAssignableFrom(method.DeclaringType);

    private static string Describe(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";

    [Fact]
    public void should_find_log_methods()
    {
        Assert.NotEmpty(LogMethods);
    }

    [Fact]
    public void should_have_the_Async_suffix_only_next_to_a_synchronous_version()
    {
        var violations = Methods
            .Where(method => method.Name.EndsWith("Async", StringComparison.Ordinal))
            .Where(method => !IsNamedByALibrary(method) && !ExtendsATypeOfALibrary(method) && !OpensAConnection(method))
            .Select(Describe);

        Rule.HasNoViolations(
            violations,
            "Without a synchronous version, the return type already says that a method is asynchronous, so its name has no "
                + "`Async` suffix:"
        );
    }

    [Fact]
    public void should_log_the_value_of_an_id()
    {
        var violations = LogMethods
            .Where(method =>
                method
                    .GetParameters()
                    .Select(parameter => Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType)
                    .Any(type => type.IsResourceId || (IsOurs(type) && type.HasNameEnding("Id")))
            )
            .Select(Describe);

        Rule.HasNoViolations(
            violations,
            "The log would say `CompanyId { Value = … }`, or have a prefixed id, which can't be used in a SQL query. A log method "
                + "takes the `Guid` of an id, `companyId.Value`:"
        );
    }
}
