using ArchUnitNET.Domain.Dependencies;

namespace AppointMe.Architecture.Tests.Domain;

public class ValueObjectTests
{
    private static readonly HashSet<string> ValueObjects =
    [
        .. Solution
            .Shared.SourceTypes.Where(type => Solution.Shared.GetType($"{type.FullName}Factory") is not null)
            .Select(type => type.FullName!),
    ];

    [Fact]
    public void should_find_value_objects()
    {
        Assert.NotEmpty(ValueObjects);
    }

    [Fact]
    public void should_be_constructed_unvalidated_only_by_persistence_code()
    {
        var violations = Solution
            .Types.Where(type => type.Assembly != Solution.Shared)
            .Where(type => !type.HasNamespaceSegment("Database"))
            .SelectMany(type =>
                type.Dependencies.OfType<MethodCallDependency>()
                    .Where(call => call.TargetMember.Name.StartsWith(".ctor", StringComparison.Ordinal))
                    .Where(call => ValueObjects.Contains(call.Target.FullName))
                    .Select(call => $"{type.FullName} calls new {call.Target.Name}(…)")
            );

        Rule.HasNoViolations(
            violations,
            "A value object's constructor does not validate. Outside a `Database` folder use Create / CreateOrNull:"
        );
    }
}
