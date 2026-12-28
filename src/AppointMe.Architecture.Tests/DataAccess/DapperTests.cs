using System.Reflection;
using ArchUnitNET.Domain.Dependencies;

namespace AppointMe.Architecture.Tests.DataAccess;

public class DapperTests
{
    private const string CompanyParameterName = "companyId";
    private const string CompanyTypeName = "CompanyId";

    private static IEnumerable<Type> Repositories =>
        Solution
            .ModuleTypes.Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => type.DependsOnNamespace("Dapper"));

    private static IEnumerable<MethodInfo> QueryMethods =>
        Repositories
            .SelectMany(type =>
                type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            )
            .Where(method => !method.IsSpecialName);

    private static bool EndsWithCompanyAndCancellationToken(ParameterInfo[] parameters) =>
        parameters
            is [
                ..,
                { Name: CompanyParameterName, ParameterType.Name: CompanyTypeName },
                { Name: "cancellationToken", ParameterType.Name: nameof(CancellationToken) },
            ];

    /// <summary>The types that the rows of its queries are read into, without those of .NET.</summary>
    private static IEnumerable<string> TypesReadBy(Type repository) =>
        repository
            .Dependencies.OfType<MethodCallDependency>()
            .Where(call => call.Target.Namespace.FullName.Split('.').Contains("Dapper"))
            .SelectMany(call => call.TargetMemberGenericArguments)
            .Select(argument => argument.Type.FullName)
            .Where(name => Solution.Types.Any(type => type.FullName == name))
            .Distinct();

    private static string Describe(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";

    [Fact]
    public void should_find_query_methods()
    {
        Assert.NotEmpty(QueryMethods);
    }

    [Fact]
    public void should_be_used_only_in_database_namespaces()
    {
        var violations = Solution
            .Types.Where(type => type.DependsOnNamespace("Dapper"))
            .Where(type => !type.HasNamespaceSegment("Database"))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "SQL lives in a `Database` folder next to the slices that use it:");
    }

    [Fact]
    public void should_find_types_that_queries_read()
    {
        Assert.NotEmpty(Repositories.SelectMany(TypesReadBy));
    }

    [Fact]
    public void should_read_into_records()
    {
        var violations = Repositories.SelectMany(repository =>
            TypesReadBy(repository)
                .Where(name => !name.EndsWith("Record", StringComparison.Ordinal))
                .Select(name => $"{repository.FullName} reads {name}")
        );

        Rule.HasNoViolations(
            violations,
            "A query reads into a …Record with the columns of its SQL, and the repository maps it to the DTO with `ToDto()`:"
        );
    }

    [Fact]
    public void should_end_query_methods_with_company_and_cancellation_token()
    {
        var violations = QueryMethods
            .Where(method => !EndsWithCompanyAndCancellationToken(method.GetParameters()))
            .Select(Describe);

        Rule.HasNoViolations(
            violations,
            "Hand-written SQL has no query filter to scope it to a company, so a public repository method "
                + "ends with `CompanyId companyId, CancellationToken cancellationToken`:"
        );
    }
}
