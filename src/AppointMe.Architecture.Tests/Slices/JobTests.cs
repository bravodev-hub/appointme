using AppointMe.Shared.Jobs;

namespace AppointMe.Architecture.Tests.Slices;

public class JobTests
{
    private static IEnumerable<Type> Registrars =>
        Solution.ModuleTypes.Where(type => type.IsClass && type.IsAssignableTo(typeof(IRecurringJobRegistrar)));

    [Fact]
    public void should_find_registrars()
    {
        Assert.NotEmpty(Registrars);
    }

    [Fact]
    public void should_keep_their_registrars_internal()
    {
        var violations = Registrars.Where(type => type.IsPublic).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "Only its module knows the registrar of a job, so it is internal:");
    }
}
