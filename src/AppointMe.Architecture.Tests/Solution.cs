using System.Reflection;
using AppointMe.Api;
using AppointMe.Shared.Identifiers;
using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;
using Assembly = System.Reflection.Assembly;
using Type = System.Type;

namespace AppointMe.Architecture.Tests;

internal static class Solution
{
    private const string ContractsSuffix = ".Contracts";

    public static Assembly Api { get; } = ApiAssembly.Instance;

    private static string RootName { get; } = Api.ShortName[..Api.ShortName.LastIndexOf('.')];

    private static IReadOnlyList<Assembly> All { get; } = LoadSolutionAssemblies();

    public static Assembly Shared { get; } = All.Single(assembly => assembly.ShortName == $"{RootName}.Shared");

    public static IReadOnlyList<Assembly> Contracts { get; } =
    [.. All.Where(assembly => assembly.ShortName.EndsWith(ContractsSuffix, StringComparison.Ordinal))];

    public static IReadOnlyList<Assembly> Modules { get; } =
    [.. All.Where(assembly => Contracts.Any(contracts => contracts.ShortName == assembly.ShortName + ContractsSuffix))];

    public static IEnumerable<Type> Types => All.SelectMany(assembly => assembly.SourceTypes);

    public static IEnumerable<Type> ModuleTypes => Modules.SelectMany(module => module.SourceTypes);

    public static IEnumerable<Type> ContractsTypes => Contracts.SelectMany(contracts => contracts.SourceTypes);

    private static ArchUnitNET.Domain.Architecture Architecture { get; } =
        new ArchLoader().LoadAssemblies([.. All]).Build();

    private static readonly Dictionary<(string Assembly, string FullName), IType> ArchitectureTypes = Architecture
        .Types.GroupBy(type => (type.Assembly.ShortName, type.FullName))
        .ToDictionary(types => types.Key, types => types.First());

    extension(Assembly assembly)
    {
        public string ShortName => assembly.GetName().Name!;

        public IEnumerable<Type> SourceTypes =>
            assembly
                .GetTypes()
                .Where(type =>
                    type is { IsNested: false, Namespace: not null }
                    && type.Namespace.StartsWith(RootName + ".", StringComparison.Ordinal)
                    && !type.Name.StartsWith('<')
                    && type.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is null
                );

        public bool IsModule => Modules.Contains(assembly);
        public bool IsContracts => Contracts.Contains(assembly);
    }

    extension(ArchUnitNET.Domain.Assembly assembly)
    {
        private string ShortName => assembly.Name.Split(',')[0];
    }

    extension(Type type)
    {
        public IReadOnlyList<ITypeDependency> Dependencies =>
            ArchitectureTypes.TryGetValue((type.Assembly.ShortName, type.FullName!), out var architectureType)
                ? architectureType.Dependencies.ToArray()
                : throw new InvalidOperationException($"{type.FullName} was not loaded into the architecture model.");

        public IEnumerable<(string Assembly, IType Target)> SolutionDependencies =>
            type
                .Dependencies.Select(dependency => (Assembly: dependency.Target.Assembly.ShortName, dependency.Target))
                .Where(dependency => dependency.Assembly != type.Assembly.ShortName)
                .Where(dependency => All.Any(assembly => assembly.ShortName == dependency.Assembly));

        public bool HasNamespaceSegment(params string[] segments) => type.Namespace!.Split('.').Any(segments.Contains);

        /// <summary>An id with its prefix, as the API has it.</summary>
        public bool IsResourceId => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ResourceId<>);

        public bool HasNameEnding(string suffix) => type.Name.EndsWith(suffix, StringComparison.Ordinal);

        public bool DependsOnNamespace(string @namespace) =>
            type.Dependencies.Any(dependency =>
                dependency.Target.Namespace.FullName == @namespace
                || dependency.Target.Namespace.FullName.StartsWith(@namespace + ".", StringComparison.Ordinal)
            );

        public bool Calls(Type declaringType, string method) =>
            type
                .Dependencies.OfType<MethodCallDependency>()
                .Any(call =>
                    call.Target.FullName == declaringType.FullName
                    && (
                        call.TargetMember.Name.StartsWith(method + "(", StringComparison.Ordinal)
                        || call.TargetMember.Name.StartsWith(method + "<", StringComparison.Ordinal)
                    )
                );
    }

    private static Assembly[] LoadSolutionAssemblies()
    {
        var loaded = new Dictionary<string, Assembly>();
        var pending = new Queue<Assembly>([Api]);

        while (pending.TryDequeue(out var assembly))
        {
            if (!loaded.TryAdd(assembly.ShortName, assembly))
            {
                continue;
            }

            foreach (var reference in assembly.GetReferencedAssemblies())
            {
                if (reference.Name!.StartsWith(RootName + ".", StringComparison.Ordinal))
                {
                    pending.Enqueue(Assembly.Load(reference));
                }
            }
        }

        return [.. loaded.Values];
    }
}
