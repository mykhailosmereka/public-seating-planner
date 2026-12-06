// Cake (C# Make) entry point. Local tool, no global install:
//   dotnet tool restore                 once per clone, installs Cake.Tool from .config/dotnet-tools.json
//   dotnet cake --target=dev            run everything through the Aspire AppHost (Ctrl+C to stop)
//   dotnet cake --target=test           build, then every backend and frontend test (default target)
//   dotnet cake --target=lint           module boundaries (architecture tests), frontend lint, format, licenses
// Options:
//   --msbuild-args="..."                extra MSBuild switches for restore, build and run
//   --sandboxed                         Claude Code sandbox only: run the built test executables through
//                                       tools/run-tests-sandboxed.sh (needs SEATINGPLANNER_TEST_POSTGRES,
//                                       docs/running-tests.md) instead of dotnet test, and skip dotnet format
// The commands are the ones in AGENTS.md § Commands; keep both in sync.

var target = Argument("target", "test");
var configuration = Argument("configuration", "Debug");
var msbuildArgs = Argument("msbuild-args", "");
var sandboxed = HasArgument("sandboxed");

var solution = "src/SeatingPlanner.slnx";
var appHost = "src/SeatingPlanner.AppHost";
var architectureTests = "tests/SeatingPlanner.Architecture.Tests";
var frontend = Directory("src/frontend");

// pnpm is a .cmd shim on Windows; Cake starts processes without a shell.
var pnpm = IsRunningOnWindows() ? "pnpm.cmd" : "pnpm";

void Run(string tool, string arguments, DirectoryPath workingDirectory = null, IDictionary<string, string> environment = null)
{
    Information("> {0} {1}", tool, arguments);
    var exitCode = StartProcess(tool, new ProcessSettings
    {
        Arguments = arguments,
        WorkingDirectory = workingDirectory ?? MakeAbsolute(Directory(".")),
        EnvironmentVariables = environment,
    });

    if (exitCode != 0)
    {
        throw new CakeException(exitCode, $"'{tool} {arguments}' failed with exit code {exitCode}.");
    }
}

// Runs backend tests: dotnet test, or with --sandboxed the built test executables (all when project is null).
void RunBackendTests(string project = null)
{
    if (sandboxed)
    {
        Run("bash", $"tools/run-tests-sandboxed.sh {project}".TrimEnd(),
            environment: new Dictionary<string, string> { ["CONFIGURATION"] = configuration });
        return;
    }

    var scope = project is null ? $"--solution {solution}" : $"--project {project}";
    Run("dotnet", $"test {scope} --no-build --configuration {configuration}");
}

Task("restore")
    .Description("Restore NuGet packages, and pnpm packages when src/frontend/node_modules is missing.")
    .Does(() =>
{
    Run("dotnet", $"restore {solution} {msbuildArgs}".TrimEnd());

    if (!DirectoryExists(frontend + Directory("node_modules")))
    {
        Run(pnpm, "install --frozen-lockfile", frontend);
    }
});

Task("build")
    .Description("Build the .NET solution.")
    .IsDependentOn("restore")
    .Does(() => Run("dotnet", $"build {solution} --no-restore --configuration {configuration} {msbuildArgs}".TrimEnd()));

Task("test")
    .Description("Run every backend test (needs Docker or SEATINGPLANNER_TEST_POSTGRES) and the frontend tests.")
    .IsDependentOn("build")
    .Does(() =>
{
    RunBackendTests();
    Run(pnpm, "test", frontend);
});

Task("lint")
    .Description("Check imports between contexts (backend architecture tests, frontend ESLint), formatting and licenses.")
    .IsDependentOn("build")
    .Does(() =>
{
    // Backend: a module may use another module only through its *.Contracts (ADR-0002).
    RunBackendTests(architectureTests);
    // Frontend: features never import each other (ADR-0006, no-restricted-imports in apps/web/eslint.config.js).
    Run(pnpm, "lint", frontend);
    Run(pnpm, "format:check", frontend);
    if (sandboxed)
    {
        Warning("Skipped dotnet format: it cannot run in the Claude Code sandbox. Run it outside: dotnet format {0} --verify-no-changes", solution);
    }
    else
    {
        Run("dotnet", $"format {solution} --verify-no-changes --no-restore");
    }
    Run("node", "tools/check-licenses.mjs");
});

Task("dev")
    .Description("Start postgres, migrations, server and webfrontend through the Aspire AppHost.")
    .IsDependentOn("restore")
    .Does(() => Run("dotnet", $"run --project {appHost} --no-restore {msbuildArgs}".TrimEnd()));

RunTarget(target);
