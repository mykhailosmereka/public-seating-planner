using SeatingPlanner.Architecture.Tests.Infrastructure;

namespace SeatingPlanner.Architecture.Tests;

/// <summary>
/// ADR-0002: a module may use another module only through its <c>*.Contracts</c> project, and a contracts project
/// holds plain interfaces and records with no EF Core or ASP.NET Core. Checked twice: on the project files
/// (catches a reference before any code uses it) and on the compiled assemblies (catches what the code really uses).
/// </summary>
public sealed class ModuleBoundaryTests
{
    // Infrastructure a contracts assembly must never depend on.
    private static readonly string[] _forbiddenInContracts =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
    ];

    [Fact]
    public void ModuleProjects_InSrc_AreFound()
    {
        // Arrange
        var srcDirectory = ModuleProjects.SrcDirectory;

        // Act
        var modules = ModuleProjects.Modules();

        // Assert
        modules.ShouldNotBeEmpty($"no SeatingPlanner.Modules.* project found in {srcDirectory}");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ModuleData), MemberType = typeof(ModuleProjects))]
    [MemberData(nameof(ModuleProjects.ContractsData), MemberType = typeof(ModuleProjects))]
    public void Assembly_OfEveryModuleProject_IsReferencedByTheseTests(string project)
    {
        // Arrange
        var path = Path.Combine(AppContext.BaseDirectory, project + ".dll");

        // Act
        var exists = File.Exists(path);

        // Assert
        exists.ShouldBeTrue($"add a <ProjectReference> to {project} in SeatingPlanner.Architecture.Tests.csproj");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ModuleData), MemberType = typeof(ModuleProjects))]
    public void ProjectReferences_OfModule_IncludeItsOwnContracts(string module)
    {
        // Arrange
        var contracts = ModuleProjects.ContractsOf(module);

        // Act
        var references = ModuleProjects.ProjectReferences(module);

        // Assert
        references.ShouldContain(contracts);
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ModuleData), MemberType = typeof(ModuleProjects))]
    public void ProjectReferences_OfModule_ContainNoOtherModuleProject(string module)
    {
        // Arrange
        var references = ModuleProjects.ProjectReferences(module);

        // Act
        var violations = references.Where(IsModuleProject).ToList();

        // Assert
        violations.ShouldBeEmpty($"{module} must reference other modules' *.Contracts, not the modules themselves");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ModuleData), MemberType = typeof(ModuleProjects))]
    public void AssemblyReferences_OfModule_ContainNoOtherModuleAssembly(string module)
    {
        // Arrange
        var references = ModuleProjects.AssemblyReferences(module);

        // Act
        var violations = references.Where(IsModuleProject).ToList();

        // Assert
        violations.ShouldBeEmpty($"{module} must use other modules only through their *.Contracts");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ContractsData), MemberType = typeof(ModuleProjects))]
    public void ProjectFile_OfContracts_HasNoPackageOrFrameworkReference(string contracts)
    {
        // Arrange
        var project = ModuleProjects.ProjectFile(contracts);

        // Act
        var references = ModuleProjects.PackageAndFrameworkReferences(contracts);

        // Assert
        references.ShouldBeEmpty($"{project} may only use the base class library");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ContractsData), MemberType = typeof(ModuleProjects))]
    public void ProjectReferences_OfContracts_ContainNoModuleProject(string contracts)
    {
        // Arrange
        var references = ModuleProjects.ProjectReferences(contracts);

        // Act
        var violations = references.Where(IsModuleProject).ToList();

        // Assert
        violations.ShouldBeEmpty($"{contracts} must not depend on a module project");
    }

    [Theory]
    [MemberData(nameof(ModuleProjects.ContractsData), MemberType = typeof(ModuleProjects))]
    public void AssemblyReferences_OfContracts_ContainNoEfCoreAspNetCoreOrModule(string contracts)
    {
        // Arrange
        var references = ModuleProjects.AssemblyReferences(contracts);

        // Act
        var violations = references
            .Where(reference => IsModuleProject(reference) || _forbiddenInContracts.Any(prefix => IsOrStartsWith(reference, prefix)))
            .ToList();

        // Assert
        violations.ShouldBeEmpty($"{contracts} must hold only plain interfaces, records and enums");
    }

    private static bool IsModuleProject(string name) =>
        ModuleProjects.IsModuleOrContracts(name) && !ModuleProjects.IsContracts(name);

    private static bool IsOrStartsWith(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);
}
