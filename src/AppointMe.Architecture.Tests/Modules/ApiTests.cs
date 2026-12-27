namespace AppointMe.Architecture.Tests.Modules;

public class ApiTests
{
    [Fact]
    public void should_use_a_module_only_through_its_configuration_namespace()
    {
        var modules = Solution.Modules.Select(module => module.ShortName).ToHashSet();

        var violations = Solution.Api.SourceTypes.SelectMany(type =>
            type.SolutionDependencies.Where(dependency => modules.Contains(dependency.Assembly))
                .Where(dependency => dependency.Target.Namespace.FullName != $"{dependency.Assembly}.Configuration")
                .Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}")
        );

        Rule.HasNoViolations(
            violations,
            "The API wires a module up through its Configuration namespace and otherwise uses only its Contracts. "
                + "Move what the API needs into the module's Contracts project, or the wiring into the module:"
        );
    }
}
