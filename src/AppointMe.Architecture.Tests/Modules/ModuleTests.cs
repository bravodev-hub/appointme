namespace AppointMe.Architecture.Tests.Modules;

public class ModuleTests
{
    [Fact]
    public void should_reach_other_modules_only_through_their_contracts()
    {
        var otherModules = Solution.Modules.Select(module => module.ShortName).ToHashSet();

        var violations = Solution.ModuleTypes
            .SelectMany(type => type.SolutionDependencies
                .Where(dependency => otherModules.Contains(dependency.Assembly))
                .Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}"));

        Rule.HasNoViolations(violations,
            "A module may use another module only through its Contracts project:");
    }
}
