using Microsoft.EntityFrameworkCore.Metadata;

namespace AppointMe.Architecture.Tests.DataAccess;

public class QueryFilterTests
{
    private const string CompanyPropertyName = "CompanyId";
    private const string CompanyFilterName = "CompanyId";

    private static IEnumerable<IEntityType> EntitiesWithACompany =>
        DbContexts
            .Types.SelectMany(type => ModelOf(type).GetEntityTypes())
            .Where(entity => entity.FindProperty(CompanyPropertyName) is not null);

    private static IModel ModelOf(Type dbContextType)
    {
        using var dbContext = DbContexts.Create(dbContextType);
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
