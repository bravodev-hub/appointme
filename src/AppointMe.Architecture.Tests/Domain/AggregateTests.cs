using AppointMe.Shared.Domain;

namespace AppointMe.Architecture.Tests.Domain;

public class AggregateTests
{
    private static IEnumerable<Type> Aggregates => Solution.Types
        .Where(type => type.IsSubclassOf(typeof(AggregateRoot)));

    [Fact]
    public void should_find_aggregates()
    {
        Assert.NotEmpty(Aggregates);
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Dapper")]
    [InlineData("Wolverine")]
    public void should_not_depend_on_infrastructure(string @namespace)
    {
        var violations = Aggregates
            .Where(type => type.DependsOnNamespace(@namespace))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, $"An aggregate is plain domain code and must not use {@namespace}:");
    }
}
