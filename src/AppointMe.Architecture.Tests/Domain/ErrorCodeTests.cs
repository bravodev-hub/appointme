using System.Reflection;
using AppointMe.Shared.Domain.Errors;
using ArchUnitNET.Domain.Dependencies;

namespace AppointMe.Architecture.Tests.Domain;

public class ErrorCodeTests
{
    private static IEnumerable<Type> TypesWithErrorCodes =>
        Solution.Types.Where(type =>
            type.Dependencies.OfType<MethodCallDependency>()
                .Where(call => call.Target.FullName == typeof(ErrorCode).FullName)
                .Any(call => call.TargetMember.Name.StartsWith(".ctor", StringComparison.Ordinal))
        );

    [Fact]
    public void should_find_error_codes()
    {
        Assert.NotEmpty(TypesWithErrorCodes);
    }

    [Fact]
    public void should_be_declared_on_a_class_with_the_error_codes_suffix()
    {
        var violations = TypesWithErrorCodes
            .Where(type => !type.HasNameEnding("ErrorCodes"))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "An error code is declared on a class named …ErrorCodes, so that the API contract lists it:"
        );
    }

    [Fact]
    public void should_be_public_fields()
    {
        var violations = TypesWithErrorCodes
            .SelectMany(type => type.GetFields(BindingFlags.NonPublic | BindingFlags.Static))
            .Where(field => field.FieldType == typeof(ErrorCode))
            .Select(field => $"{field.DeclaringType!.FullName}.{field.Name}");

        Rule.HasNoViolations(
            violations,
            "An error code is a public static readonly field, so that the API contract lists it:"
        );
    }
}
