using System.Reflection;
using Wolverine.Attributes;

namespace AppointMe.Architecture.Tests.Modules;

public class ModuleTests
{
    [Fact]
    public void should_reach_other_modules_only_through_their_contracts()
    {
        var otherModules = Solution.Modules.Select(module => module.ShortName).ToHashSet();

        var violations = Solution.ModuleTypes.SelectMany(type =>
            type.SolutionDependencies.Where(dependency => otherModules.Contains(dependency.Assembly))
                .Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}")
        );

        Rule.HasNoViolations(violations, "A module may use another module only through its Contracts project:");
    }

    [Fact]
    public void should_be_registered_with_Wolverine()
    {
        var violations = Solution
            .Modules.Where(module => module.GetCustomAttribute<WolverineModuleAttribute>() is null)
            .Select(module => module.ShortName);

        Rule.HasNoViolations(
            violations,
            "A module declares `[assembly: WolverineModule]`, or Wolverine doesn't look for its handlers:"
        );
    }
}
