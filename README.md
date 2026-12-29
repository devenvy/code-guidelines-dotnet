# DevEnvy.CodeGuidelines

Shared analyzers, rule severities, build defaults and test settings for DevEnvy .NET repositories.
The .NET sibling of [code-guidelines-ecma](https://github.com/devenvy/code-guidelines-ecma).

One package reference gives a repository:

- **Analyzers** — Meziantou.Analyzer, StyleCop.Analyzers, Microsoft.CodeAnalysis.BannedApiAnalyzers
  and Microsoft.VisualStudio.Threading.Analyzers, plus every SDK analyzer (`CA*`, `IDE*`) with
  `AnalysisMode=All` and code style enforced in the build.
- **Every rule decided** — one `.editorconfig` that lists every rule of every analyzer with its
  severity, written into each project.
- **Build defaults** — `Nullable`, warnings as errors outside Debug, XML documentation, invariant
  globalization, latest language version.
- **Test settings** — MSTest and Microsoft.Testing.Platform defaults: parallelism, cooperative
  timeouts, hang dumps, TRX and coverage reports.
- **A weakening check** — outside Debug, the build fails when a project switches off warnings as
  errors, nullable, the analyzers or their settings, or silences an enforced rule project-wide.

## Quick start

Reference the package for every project in `Directory.Build.props` at the repository root:

```xml
<Project>
  <PropertyGroup>
    <!-- Microsoft test platform extensions (hang dump, retry, reports). Restore reads this, so it
         cannot come from the package. Leave it out with MSTest.Sdk and UseVSTest=true. -->
    <TestingExtensionsProfile>AllMicrosoft</TestingExtensionsProfile>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="DevEnvy.CodeGuidelines" Version="1.0.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

With central package management, put the version in `Directory.Packages.props` instead.

Remove `Nullable`, `ImplicitUsings`, `LangVersion` and `TreatWarningsAsErrors` from your `.csproj`
files (Visual Studio adds them to new projects); the package sets them.

### Project files

Nothing in a project file is needed for the package. A web API, a console app and its tests:

```xml
<!-- src/MyApp.Web/MyApp.Web.csproj -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```xml
<!-- src/MyApp.Worker/MyApp.Worker.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting" />
  </ItemGroup>

  <ItemGroup>
    <InternalsVisibleTo Include="MyApp.Tests" />
  </ItemGroup>
</Project>
```

```xml
<!-- test/MyApp.Tests/MyApp.Tests.csproj: MSTest.Sdk makes it a test project, so it gets the test
     relaxations and test settings -->
<Project Sdk="MSTest.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\MyApp.Web\MyApp.Web.csproj" />
    <ProjectReference Include="..\..\src\MyApp.Worker\MyApp.Worker.csproj" />
  </ItemGroup>
</Project>
```

Code then follows the house style the rules enforce, for example:

```csharp
// <copyright file="Program.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MyApp.Worker
{
    /// <summary>
    /// Entry point of the worker.
    /// </summary>
    internal static class Program
    {
        private static async Task Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddHostedService<HeartbeatWorker>();

            using var host = builder.Build();
            await host.RunAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }
}
```

`test/Corpus/` in this repository has more code written to pass every rule.

### One-time repository setup

The package only touches files inside each project directory, so a few repository files are yours to
add once.

`.gitignore` — start from `dotnet new gitignore`, then add:

```gitignore
# Per-project .editorconfig copies written by DevEnvy.CodeGuidelines
**/.editorconfig
!/.editorconfig
```

The copies are rewritten from the package on every build. Committing them instead also works; they
then change in the same PR as the package version. An `.editorconfig` you write yourself in a subfolder
(see [Relaxing a rule](#relaxing-a-rule)) is caught by that pattern too: add it with `git add -f`.

`.editorconfig` at the repository root, for editors and files outside projects:

```ini
root = true

[*]
charset = utf-8
end_of_line = lf
insert_final_newline = true
trim_trailing_whitespace = true
indent_style = space
indent_size = 2

[*.{cs,csx}]
indent_size = 4

[*.{cmd,bat,ps1}]
end_of_line = crlf
```

`global.json` — pin the SDK, and use the Microsoft.Testing.Platform runner for `dotnet test`:

```json
{
  "sdk": { "version": "10.0.100", "rollForward": "latestFeature" },
  "msbuild-sdks": { "MSTest.Sdk": "4.5.3" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

## Rules

Every rule of every bundled analyzer has a line in the package's `.editorconfig`, with its default
severity and description in the comment:

```ini
dotnet_diagnostic.CA2016.severity = warning # default: Info; Forward the 'CancellationToken' parameter to methods
dotnet_diagnostic.CA2007.severity = none # reason: no synchronization context in our apps; default: Warning; Consider calling ConfigureAwait on the awaited task
dotnet_diagnostic.MA0215.severity = warning # not vetted; default: Info; ...
```

`warning` fails any non-Debug build (warnings are errors outside Debug), so a local Debug build shows
problems without stopping you, and CI does not let them through.

**New rules arrive on.** When an analyzer update ships new rules, they are added as `warning` and
marked `not vetted` until a maintainer reviews them. A new rule is only released after it passes this
repository's own code and a house-style corpus, so a rule that contradicts an existing one is caught
here, not in your build. A rule that fires on your code anyway is a finding to fix, or a reason to send
a PR here.

The package's `.editorconfig` is written into each project directory. It starts with `root = true`,
so for the files of that project it replaces any `.editorconfig` above it rather than adding to it. An
`.editorconfig` already in a project directory that the package did not write is left alone and the
build fails with `CG0003`; move those settings to a subfolder. This includes a project whose directory
is the repository root. Test projects (`IsTestProject` or `EnableMSTestRunner`) get a few
relaxations appended: no XML documentation or file headers, underscores in test names, direct
`ILogger` calls, string comparisons without a comparer, and some MSTest layout rules.

### Relaxing a rule

Suppress a single finding where it happens, with a reason:

```csharp
#pragma warning disable CA1031 // Justification: last-resort handler for the worker loop.
catch (Exception ex)
#pragma warning restore CA1031
```

or `[SuppressMessage("...", "CA1031", Justification = "...")]` on a member. To relax a rule for a
folder, such as generated code, add an `.editorconfig` in a subfolder of the project; it takes
precedence for the files below it.

Do not use `NoWarn` or `WarningsNotAsErrors`: they exempt a whole project silently, and a build
outside Debug fails with `CG0002` when either lists an enforced rule or a nullable warning. To change a
rule for everyone, send a PR here.

### Banned APIs

`RS0030` from `BannedSymbols.txt`:

| Banned | Use instead |
|---|---|
| `Guid.NewGuid()` | `Guid.CreateVersion7()` — ids that sort by creation time (.NET 9 and later; on older targets, suppress at the call site or use a library) |

A `BannedSymbols.txt` in your project adds bans; the analyzer combines all of them.

## Properties

| Property | Default | |
|---|---|---|
| `CodeGuidelinesCompanyName` | `DevEnvy` | Company in the file header StyleCop expects (`// <copyright file="X.cs" company="...">`) |
| `CodeGuidelinesMsTestWorkers` | `0` | Tests run at once within a test project. `0` = one per processor. Also read from an environment variable of the same name |
| `CodeGuidelinesTestParallelize` | `true` | Whether tests within a project run in parallel |
| `CodeGuidelinesTestParallelScope` | `method` | `method` (any two tests may run together) or `class` |
| `CodeGuidelinesTestTimeoutMs` | `300000` | Per-test timeout. Cooperative: MSTest cancels `TestContext.CancellationToken`, so pass it to everything a test awaits |
| `CodeGuidelinesTestMapInconclusiveToFailed` | `true` | Report `Assert.Inconclusive` as a failure |
| `CodeGuidelinesTestHangDumpTimeout` | `15m` | A test running this long fails the run, lists the tests still running and writes a dump. `none` turns it off. Needs `TestingExtensionsProfile` (above) |
| `CodeGuidelinesTestSessionTimeout` | `30m` | Limit for a whole test project's run |
| `CodeGuidelinesTestCoverage` | `true` | Collect code coverage (`<assembly>.cobertura.xml`) |

Set any of them in `Directory.Build.props` or a project file, or with `-p:Name=value`. An override
replaces only that setting; the rest keep following the package, including later changes.

The test settings are written to `<assembly>.testconfig.json` in the output directory, which the test
host finds by itself, so they apply in Visual Studio and `dotnet test` alike. A `testconfig.json` in a
project directory replaces that file entirely and opts the project out of every package default, so
it raises warning `CG0001`; override the properties instead.

## Diagnostics

| Code | |
|---|---|
| `CG0001` | warning: a project-directory `testconfig.json` replaces the package's test settings |
| `CG0002` | error outside Debug: the project changes `TreatWarningsAsErrors`, `CodeAnalysisTreatWarningsAsErrors`, `Nullable`, `RunAnalyzers`, `RunAnalyzersDuringBuild`, `EnableNETAnalyzers`, `EnforceCodeStyleInBuild` or `AnalysisMode`, or `NoWarn`/`WarningsNotAsErrors` lists an enforced rule, `nullable` or a nullable warning (`CS86xx`–`CS89xx`) |
| `CG0003` | error: the project directory has an `.editorconfig` the package did not write |

## Supported .NET versions

Every .NET version Microsoft currently supports, as a target framework. CI builds the corpus for each
one, and follows .NET releases and end-of-life dates on its own. Building needs .NET SDK 9.0.100 or
later (some bundled analyzers need its compiler); a project targeting `net8.0` builds fine with it.

## Versioning

Releases happen automatically when something that ships changes:

- **minor** — rules added, removed or changed in severity;
- **patch** — anything else, such as analyzer updates without rule changes, or fixes;
- **major** — cut by hand for breaking changes, such as dropping an SDK.

What changed in each version, including the rule tables, is in the
[release notes](https://github.com/devenvy/code-guidelines-dotnet/releases).

## License

MIT
