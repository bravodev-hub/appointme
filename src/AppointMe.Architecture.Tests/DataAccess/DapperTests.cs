namespace AppointMe.Architecture.Tests.DataAccess;

public class DapperTests
{
    [Fact]
    public void should_be_used_only_in_database_namespaces()
    {
        var violations = Solution.Types
            .Where(type => type.DependsOnNamespace("Dapper"))
            .Where(type => !type.HasNamespaceSegment("Database"))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "SQL lives in a `Database` folder next to the slices that use it:");
    }
}
