using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using AppointMe.Shared.Domain;

namespace AppointMe.Architecture.Tests.Slices;

/// <summary>What goes into a slice and comes out of it, and what its queries read.</summary>
public class DataTypeTests
{
    private static readonly string[] Messages = ["Command", "Query"];
    private static readonly string[] Suffixes = [.. Messages, "Request", "Response", "Dto", "Record"];
    private static readonly Type[] ReadOnlyCollections = [typeof(IReadOnlyList<>), typeof(IReadOnlyDictionary<,>)];

    private static IEnumerable<Type> DataTypes =>
        Solution
            .Types.Where(type =>
                type is { IsClass: true, IsNested: false } and not { IsAbstract: true, IsSealed: true }
            )
            .Where(type => Suffixes.Any(type.HasNameEnding));

    private static IEnumerable<PropertyInfo> Properties =>
        DataTypes.SelectMany(type =>
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        );

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;

    private static bool CanBeSetLater(PropertyInfo property) =>
        property.SetMethod is { } setter
        && !setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));

    private static bool IsCollection(Type type) => type != typeof(string) && type.IsAssignableTo(typeof(IEnumerable));

    private static bool IsReadOnlyCollection(Type type) =>
        type.IsGenericType && ReadOnlyCollections.Contains(type.GetGenericTypeDefinition());

    /// <summary>The type of a value, of the items of a list, a page or a dictionary, or of the cases of a union.</summary>
    private static IEnumerable<Type> TypesIn(Type type) =>
        type switch
        {
            { IsResourceId: true } => [type],
            { IsGenericType: true } => type.GetGenericArguments().SelectMany(TypesIn),
            _ when type.IsAssignableTo(typeof(IUnion)) => type.GetConstructors()
                .SelectMany(unionCase => unionCase.GetParameters())
                .SelectMany(parameter => TypesIn(parameter.ParameterType)),
            _ => [type],
        };

    [Fact]
    public void should_find_data_types_of_every_kind()
    {
        Assert.All(Suffixes, suffix => Assert.Contains(DataTypes, type => type.HasNameEnding(suffix)));
    }

    [Fact]
    public void should_be_records()
    {
        var violations = DataTypes.Where(type => !IsRecord(type)).Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "A request, command, query, response, DTO or …Record is a record:");
    }

    [Fact]
    public void should_name_every_value_where_it_is_set()
    {
        var violations = DataTypes
            .Where(type => type.GetConstructors().Any(constructor => constructor.GetParameters().Length > 0))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(
            violations,
            "A request, command, query, response, DTO or …Record has `required … { get; init; }` properties, not positional "
                + "parameters:"
        );
    }

    [Fact]
    public void should_not_change_after_creation()
    {
        var violations = Properties
            .Where(CanBeSetLater)
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}");

        Rule.HasNoViolations(
            violations,
            "A property of a request, command, query, response, DTO or …Record is `init`, not `set`:"
        );
    }

    [Fact]
    public void should_have_the_Dto_suffix_inside_a_request_or_response()
    {
        var violations = Properties
            .Where(property => !Messages.Any(property.DeclaringType!.HasNameEnding))
            .SelectMany(property => TypesIn(property.PropertyType))
            .Where(type => type.IsClass && Solution.ModuleTypes.Contains(type) && !type.HasNameEnding("Dto"))
            .Select(type => type.FullName!)
            .Distinct();

        Rule.HasNoViolations(violations, "A type inside a request, response or DTO is a …Dto:");
    }

    [Fact]
    public void should_name_an_id_after_what_it_identifies()
    {
        var violations = Properties
            .Where(property => property.Name == "Id" && Messages.Any(property.DeclaringType!.HasNameEnding))
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}");

        Rule.HasNoViolations(violations, "An id in a command or query is named in full, `EmployeeId` and not `Id`:");
    }

    [Fact]
    public void should_say_what_an_id_identifies()
    {
        var violations = Properties
            .Where(property => !property.DeclaringType!.HasNameEnding("Record"))
            .Where(property => !property.DeclaringType!.Assembly.IsContracts)
            .Where(property => TypesIn(property.PropertyType).Contains(typeof(Guid)))
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}");

        Rule.HasNoViolations(
            violations,
            "A `Guid` can be the id of anything. A request, response or DTO has a `ResourceId<CustomerId>`, and a command or "
                + "query a `CustomerId`:"
        );
    }

    [Fact]
    public void should_have_ids_with_their_prefix_in_the_api()
    {
        var violations = Properties
            .Where(property => !Messages.Append("Record").Any(property.DeclaringType!.HasNameEnding))
            .Where(property => TypesIn(property.PropertyType).Any(type => type.IsAssignableTo(typeof(IId))))
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}");

        Rule.HasNoViolations(
            violations,
            "Callers would see `{ \"value\": … }` instead of the id with its prefix. A request, response or DTO has a "
                + "`ResourceId<CustomerId>`:"
        );
    }

    [Fact]
    public void should_have_read_only_collections()
    {
        var violations = Properties
            .Where(property => IsCollection(property.PropertyType) && !IsReadOnlyCollection(property.PropertyType))
            .Select(property => $"{property.DeclaringType!.FullName}.{property.Name}");

        Rule.HasNoViolations(
            violations,
            "A collection in a request, command, query, response, DTO or …Record is an IReadOnlyList or IReadOnlyDictionary:"
        );
    }
}
