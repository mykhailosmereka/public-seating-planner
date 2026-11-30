using System.Reflection;
using System.Xml.Linq;

namespace SeatingPlanner.Architecture.Tests.Infrastructure;

/// <summary>
/// Finds the module projects (<c>src/SeatingPlanner.Modules.{Name}</c>) and their contracts
/// (<c>src/SeatingPlanner.Modules.{Name}.Contracts</c>), so a new module is checked without editing the tests.
/// </summary>
internal static class ModuleProjects
{
    public const string ModulePrefix = "SeatingPlanner.Modules.";
    public const string ContractsSuffix = ".Contracts";

    private static readonly Lazy<string> _srcDirectory = new(FindSrcDirectory);

    public static string SrcDirectory => _srcDirectory.Value;

    /// <summary>Every <c>SeatingPlanner.Modules.*</c> project (module or contracts) that has a project file.</summary>
    public static IReadOnlyList<string> All() =>
        [.. Directory.GetDirectories(SrcDirectory, ModulePrefix + "*")
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => File.Exists(ProjectFile(name)))
            .Order(StringComparer.Ordinal)];

    public static IReadOnlyList<string> Modules() => [.. All().Where(name => !IsContracts(name))];

    public static IReadOnlyList<string> Contracts() => [.. All().Where(IsContracts)];

    public static TheoryData<string> ModuleData() => [.. Modules()];

    public static TheoryData<string> ContractsData() => [.. Contracts()];

    public static bool IsModuleOrContracts(string name) => name.StartsWith(ModulePrefix, StringComparison.Ordinal);

    public static bool IsContracts(string name) => name.EndsWith(ContractsSuffix, StringComparison.Ordinal);

    public static string ContractsOf(string module) => module + ContractsSuffix;

    public static string ProjectFile(string name) => Path.Combine(SrcDirectory, name, name + ".csproj");

    /// <summary>The project names this project references through <c>&lt;ProjectReference&gt;</c>.</summary>
    public static IReadOnlyList<string> ProjectReferences(string name) =>
        [.. Elements(name, "ProjectReference")
            .Select(e => (string?)e.Attribute("Include"))
            .OfType<string>()
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))];

    /// <summary>The <c>&lt;PackageReference&gt;</c> and <c>&lt;FrameworkReference&gt;</c> items of this project.</summary>
    public static IReadOnlyList<string> PackageAndFrameworkReferences(string name) =>
        [.. Elements(name, "PackageReference").Concat(Elements(name, "FrameworkReference"))
            .Select(e => $"{e.Name.LocalName} {(string?)e.Attribute("Include")}")];

    /// <summary>The assembly names the compiled assembly of this project actually references.</summary>
    public static IReadOnlyList<string> AssemblyReferences(string name) =>
        [.. Assembly.Load(new AssemblyName(name))
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .OfType<string>()];

    private static IEnumerable<XElement> Elements(string name, string localName) =>
        XDocument.Load(ProjectFile(name)).Descendants().Where(e => e.Name.LocalName == localName);

    private static string FindSrcDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "src", "SeatingPlanner.slnx")))
            {
                return Path.Combine(directory.FullName, "src");
            }
        }

        throw new InvalidOperationException($"No src/SeatingPlanner.slnx above {AppContext.BaseDirectory}.");
    }
}
