using Microsoft.EntityFrameworkCore;

namespace AppointMe.Architecture.Tests.DataAccess;

public class MigrationTests
{
    private static bool HasPendingModelChanges(Type dbContextType)
    {
        using var dbContext = DbContexts.Create(dbContextType);
        return dbContext.Database.HasPendingModelChanges();
    }

    [Fact]
    public void should_find_a_db_context()
    {
        Assert.NotEmpty(DbContexts.Types);
    }

    [Fact]
    public void should_exist_for_every_change_of_the_model()
    {
        var violations = DbContexts.Types.Where(HasPendingModelChanges).Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "The model has changed since the last migration. Add one with "
                + "`dotnet ef migrations add <Name> --context <DbContext>` in the module's project directory:"
        );
    }
}
