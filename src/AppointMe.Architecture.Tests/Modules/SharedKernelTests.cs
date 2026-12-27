namespace AppointMe.Architecture.Tests.Modules;

public class SharedKernelTests
{
    [Fact]
    public void should_not_depend_on_any_other_project()
    {
        var violations = Solution.Shared.SourceTypes.SelectMany(type =>
            type.SolutionDependencies.Select(dependency => $"{type.FullName} uses {dependency.Target.FullName}")
        );

        Rule.HasNoViolations(violations, "The shared kernel must not know about any module:");
    }
}
