using Microsoft.EntityFrameworkCore;

namespace AppointMe.Architecture.Tests.DataAccess;

internal static class DbContexts
{
    public static IEnumerable<Type> Types => Solution.ModuleTypes.Where(type => type.IsAssignableTo(typeof(DbContext)));

    /// <summary>
    /// Creates a context that knows its model but has no database. The model needs only the options. What else a
    /// DbContext takes is used when a query runs.
    /// </summary>
    public static DbContext Create(Type dbContextType)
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

        return (DbContext)Activator.CreateInstance(dbContextType, arguments)!;
    }
}
