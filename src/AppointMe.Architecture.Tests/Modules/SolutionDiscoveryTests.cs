namespace AppointMe.Architecture.Tests.Modules;

public class SolutionDiscoveryTests
{
    [Fact]
    public void should_find_modules()
    {
        Assert.NotEmpty(Solution.Modules);
    }

    [Fact]
    public void should_find_a_contracts_assembly_for_every_module()
    {
        Assert.Equal(Solution.Modules.Count, Solution.Contracts.Count);
    }
}
