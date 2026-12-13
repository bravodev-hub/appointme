using System.Reflection;
using AppointMe.Shared.Authorization.Permissions;

namespace AppointMe.Architecture.Tests.Domain;

public class PermissionTests
{
    private const BindingFlags AnyDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
                                             | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static IEnumerable<FieldInfo> PermissionFields => Solution.Types
        .Where(type => type.Assembly != Solution.Shared)
        .SelectMany(type => type.GetFields(AnyDeclared))
        .Where(permission => typeof(Permission).IsAssignableFrom(permission.FieldType))
        .Where(permission => !permission.Name.StartsWith('<'));

    private static string Describe(FieldInfo permission) => $"{permission.DeclaringType!.FullName}.{permission.Name}";

    [Fact]
    public void should_find_permissions()
    {
        Assert.NotEmpty(PermissionFields);
    }

    [Fact]
    public void should_be_declared_on_a_static_class()
    {
        var violations = PermissionFields
            .Where(permission => permission.DeclaringType is not { IsAbstract: true, IsSealed: true })
            .Select(Describe);

        Rule.HasNoViolations(violations, "A permission is declared on a static class:");
    }

    [Fact]
    public void should_be_declared_on_a_class_with_the_permissions_suffix()
    {
        var violations = PermissionFields
            .Where(permission => !permission.DeclaringType!.HasNameEnding("Permissions"))
            .Select(Describe);

        Rule.HasNoViolations(violations, "A permission is declared on a class named …Permissions:");
    }

    [Fact]
    public void should_be_public()
    {
        var violations = PermissionFields
            .Where(permission => !permission.IsPublic)
            .Select(Describe);

        Rule.HasNoViolations(violations, "A permission field is public:");
    }

    [Fact]
    public void should_be_static()
    {
        var violations = PermissionFields
            .Where(permission => !permission.IsStatic)
            .Select(Describe);

        Rule.HasNoViolations(violations, "A permission field is static:");
    }

    [Fact]
    public void should_be_readonly()
    {
        var violations = PermissionFields
            .Where(permission => !permission.IsInitOnly)
            .Select(Describe);

        Rule.HasNoViolations(violations, "A permission field is readonly:");
    }
}
