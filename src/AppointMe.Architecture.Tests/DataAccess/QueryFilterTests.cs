using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppointMe.Architecture.Tests.DataAccess;

public class QueryFilterTests
{
    private const string CompanyPropertyName = "CompanyId";
    private const string CompanyFilterName = "CompanyId";

    private static IEnumerable<IEntityType> EntitiesWithACompany =>
        Solution
            .ModuleTypes.Where(type => type.IsAssignableTo(typeof(DbContext)))
            .SelectMany(type => ModelOf(type).GetEntityTypes())
            .Where(entity => entity.FindProperty(CompanyPropertyName) is not null);

    // The model needs only the options. What else a DbContext takes is used when a query runs.
    private static IModel ModelOf(Type dbContextType)
    {
        var optionsBuilder = (DbContextOptionsBuilder)
            Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(dbContextType))!;
        var options = optionsBuilder.UseSqlServer().Options;

        var arguments = dbContextType
            .GetConstructors()
            .Single()
            .GetParameters()
            .Select(parameter => parameter.ParameterType.IsInstanceOfType(options) ? options : null)
            .ToArray();

        using var dbContext = (DbContext)Activator.CreateInstance(dbContextType, arguments)!;
        return dbContext.Model;
    }

    [Fact]
    public void should_find_entities_with_a_company()
    {
        Assert.NotEmpty(EntitiesWithACompany);
    }

    [Fact]
    public void should_be_on_every_entity_with_a_company()
    {
        var violations = EntitiesWithACompany
            .Where(entity => entity.GetDeclaredQueryFilters().All(filter => filter.Key != CompanyFilterName))
            .Select(entity => entity.ClrType.FullName!);

        Rule.HasNoViolations(
            violations,
            "An entity with a `CompanyId` has the `CompanyId` query filter in its `DbContext`, "
                + "so that a query reads only the rows of the message's company:"
        );
    }
}
