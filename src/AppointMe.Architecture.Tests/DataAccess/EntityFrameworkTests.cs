using ArchUnitNET.Domain.Dependencies;
using Microsoft.EntityFrameworkCore;

namespace AppointMe.Architecture.Tests.DataAccess;

public class EntityFrameworkTests
{
    private static IEnumerable<Type> QueryExtensions =>
        Solution.ModuleTypes.Where(type => type.HasNamespaceSegment("Database") && type.HasNameEnding("Queries"));

    private static bool CallsDbSet(Type type, string method) =>
        type
            .Dependencies.OfType<MethodCallDependency>()
            .Any(call =>
                call.Target.FullName.StartsWith(typeof(DbSet<>).FullName!, StringComparison.Ordinal)
                && call.TargetMember.Name.StartsWith(method + "(", StringComparison.Ordinal)
            );

    [Fact]
    public void should_find_query_extensions()
    {
        Assert.NotEmpty(QueryExtensions);
    }

    [Fact]
    public void should_keep_query_extensions_internal()
    {
        var violations = QueryExtensions.Where(type => type.IsPublic).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "Only its module queries its entities, so a …Queries class is internal:");
    }

    [Fact]
    public void should_find_code_that_adds_entities()
    {
        Assert.Contains(Solution.ModuleTypes, type =>
            CallsDbSet(type, nameof(DbSet<>.Add)) || CallsDbSet(type, nameof(DbSet<>.AddAsync))
        );
    }

    [Fact]
    public void should_add_entities_with_Add()
    {
        var violations = Solution
            .ModuleTypes.Where(type => CallsDbSet(type, nameof(DbSet<>.AddAsync)))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "`AddAsync` is only for a key that the database generates in advance. An entity here comes with its id, so it is "
                + "added with `Add`:"
        );
    }
}
