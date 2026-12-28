namespace AppointMe.Architecture.Tests.Modules;

public class TypeTests
{
    private static IEnumerable<Type> Classes =>
        Solution
            .Types.Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => !type.HasNamespaceSegment("Migrations"));

    private static HashSet<Type> BaseTypes { get; } =
    [
        .. Solution
            .Types.Select(type => type.BaseType)
            .OfType<Type>()
            .Select(type => type.IsGenericType ? type.GetGenericTypeDefinition() : type),
    ];

    [Fact]
    public void should_find_classes()
    {
        Assert.NotEmpty(Classes);
    }

    [Fact]
    public void should_be_sealed_when_nothing_inherits_from_them()
    {
        var violations = Classes
            .Where(type => !type.IsSealed && !BaseTypes.Contains(type))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "A class or record is sealed until another type inherits from it:");
    }
}
