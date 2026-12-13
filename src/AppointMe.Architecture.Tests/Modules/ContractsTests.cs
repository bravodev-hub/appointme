namespace AppointMe.Architecture.Tests.Modules;

public class ContractsTests
{
    [Fact]
    public void should_depend_only_on_the_shared_kernel_and_other_contracts()
    {
        var allowed = Solution.Contracts
            .Append(Solution.Shared)
            .Select(assembly => assembly.ShortName)
            .ToHashSet();

        var violations = Solution.ContractsTypes.SelectMany(type => type.SolutionDependencies
            .Where(dependency => !allowed.Contains(dependency.Assembly))
            .Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}"));

        Rule.HasNoViolations(violations,
            "A Contracts project may use only the shared kernel and other Contracts projects:");
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Dapper")]
    public void should_not_depend_on_infrastructure(string @namespace)
    {
        var violations = Solution.ContractsTypes
            .Where(type => type.DependsOnNamespace(@namespace))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, $"A Contracts project holds plain messages and must not use {@namespace}:");
    }
}
