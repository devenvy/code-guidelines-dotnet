// <copyright file="AnalyzerCatalog.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// Lists every C# rule the guideline analyzers ship.
    /// </summary>
    /// <remarks>
    /// Analyzer assemblies are found with 'dotnet msbuild -getItem:Analyzer' on the RuleDiscovery
    /// project, which includes the SDK's analyzers as well as package ones, then loaded into an
    /// isolated load context whose Roslyn references resolve to this tool's own Roslyn. Loading them
    /// directly, instead of through an MSBuild workspace, keeps the tool independent of the SDK's Roslyn
    /// version.
    /// </remarks>
    internal static class AnalyzerCatalog
    {
        /// <summary>
        /// Discovers the rules.
        /// </summary>
        /// <param name="discoveryProject">Path of RuleDiscovery.csproj.</param>
        /// <param name="log">Receives progress and warnings.</param>
        /// <param name="cancellationToken">Cancels the MSBuild call.</param>
        /// <returns>Rules in discovery order, one per id.</returns>
        internal static async Task<IReadOnlyList<DiscoveredRule>> DiscoverAsync(string discoveryProject, TextWriter log, CancellationToken cancellationToken)
        {
            var paths = await AnalyzerPathsAsync(discoveryProject, cancellationToken).ConfigureAwait(false);
            var features = FindFeaturesAnalyzer(paths);
            if (features is null)
            {
                await log.WriteLineAsync("warning: Microsoft.CodeAnalysis.CSharp.Features.dll not found; IDE0001, IDE0002 and the other Features rules will be missing.").ConfigureAwait(false);
            }
            else if (!paths.Contains(features, StringComparer.OrdinalIgnoreCase))
            {
                paths.Add(features);
            }

            var warnings = new List<string>();
            var rules = Load(paths, warnings);
            foreach (var warning in warnings)
            {
                await log.WriteLineAsync($"warning: {warning}").ConfigureAwait(false);
            }

            return rules;
        }

        private static async Task<List<string>> AnalyzerPathsAsync(string project, CancellationToken cancellationToken)
        {
            var start = new ProcessStartInfo("dotnet", ["msbuild", project, "-restore", "-target:Build", "-getItem:Analyzer"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet msbuild.");
            var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errors = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"dotnet msbuild failed ({process.ExitCode.ToString(CultureInfo.InvariantCulture)}):\n{await output.ConfigureAwait(false)}\n{await errors.ConfigureAwait(false)}");
            }

            // msbuild prints build output before the JSON when the project is built first
            var text = await output.ConfigureAwait(false);
            using var document = JsonDocument.Parse(text[text.IndexOf('{', StringComparison.Ordinal)..]);
            return document.RootElement.GetProperty("Items").GetProperty("Analyzer").EnumerateArray()
                .Select(static item => item.GetProperty("FullPath").GetString())
                .OfType<string>()
                .Where(static path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Finds the C# Features analyzer (IDE0001, IDE0002, ...). It ships inside the SDK's
        /// dotnet-format tool rather than as an analyzer, so MSBuild never lists it.
        /// </summary>
        private static string? FindFeaturesAnalyzer(List<string> paths)
        {
            // <sdk>/Sdks/Microsoft.NET.Sdk/codestyle/cs/Microsoft.CodeAnalysis.CSharp.CodeStyle.dll
            var codeStyle = paths.FirstOrDefault(static p =>
                p.Replace('\\', '/').Contains("/codestyle/cs/", StringComparison.OrdinalIgnoreCase)
                && p.EndsWith("Microsoft.CodeAnalysis.CSharp.CodeStyle.dll", StringComparison.OrdinalIgnoreCase));
            if (codeStyle is not null)
            {
                var candidate = FeaturesUnder(Path.GetFullPath(Path.Join(Path.GetDirectoryName(codeStyle), "..", "..", "..", "..")));
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            // Fallback: <dotnet root>/shared/Microsoft.NETCore.App/<version>/ -> newest SDK that has it
            var sdkDirectory = Path.Join(Path.GetFullPath(Path.Join(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..")), "sdk");
            if (!Directory.Exists(sdkDirectory))
            {
                return null;
            }

            return Directory.EnumerateDirectories(sdkDirectory)
                .OrderByDescending(static d => SdkVersion(Path.GetFileName(d)))
                .Select(FeaturesUnder)
                .FirstOrDefault(File.Exists);
        }

        private static string FeaturesUnder(string sdkRoot)
            => Path.Join(sdkRoot, "DotnetTools", "dotnet-format", "Microsoft.CodeAnalysis.CSharp.Features.dll");

        private static Version SdkVersion(string directoryName)
        {
            var cut = directoryName.IndexOf('-', StringComparison.Ordinal);
            return Version.TryParse(cut < 0 ? directoryName : directoryName[..cut], out var version) ? version : new Version(0, 0);
        }

        private static List<DiscoveredRule> Load(List<string> paths, List<string> warnings)
        {
            var directories = paths.Select(Path.GetDirectoryName).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var context = new AssemblyLoadContext("Analyzers");
            context.Resolving += (loader, name) =>
            {
                try
                {
                    // Roslyn and its dependencies resolve to this tool's copies
                    return AssemblyLoadContext.Default.LoadFromAssemblyName(name);
                }
                catch (FileNotFoundException)
                {
                    // not one of ours: look next to the analyzers
                }

                var sibling = directories.Select(d => Path.Join(d, $"{name.Name}.dll")).FirstOrDefault(File.Exists);
                return sibling is null ? null : loader.LoadFromAssemblyPath(sibling);
            };

            var rules = new List<DiscoveredRule>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                var analyzerName = Path.GetFileNameWithoutExtension(path);
                Type[] types;
                try
                {
                    types = LoadableTypes(context.LoadFromAssemblyPath(path));
                }
                catch (Exception ex) when (ex is FileLoadException or BadImageFormatException or FileNotFoundException)
                {
                    warnings.Add($"could not load {analyzerName}: {ex.Message}");
                    continue;
                }

                var fixable = FixableIds(types);
                foreach (var descriptor in Descriptors(types, warnings))
                {
                    // One id can have several descriptors (message variants) and appear in two analyzer
                    // types; .editorconfig keys on the id alone, so the first one wins.
                    if (seen.Add(descriptor.Id))
                    {
                        rules.Add(new DiscoveredRule(
                            descriptor.Id,
                            analyzerName,
                            descriptor.Title.ToString(CultureInfo.InvariantCulture),
                            descriptor.Description.ToString(CultureInfo.InvariantCulture),
                            descriptor.DefaultSeverity.ToString(),
                            string.IsNullOrWhiteSpace(descriptor.HelpLinkUri) ? null : descriptor.HelpLinkUri,
                            fixable.Contains(descriptor.Id)));
                    }
                }
            }

            return rules;
        }

        private static Type[] LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                // Code fixes can reference workspace types that do not load; the analyzers still do.
                return ex.Types.OfType<Type>().ToArray();
            }
        }

        private static IEnumerable<DiagnosticDescriptor> Descriptors(Type[] types, List<string> warnings)
        {
            foreach (var type in types)
            {
                if (type.IsAbstract || !typeof(DiagnosticAnalyzer).IsAssignableFrom(type))
                {
                    continue;
                }

                var attribute = type.GetCustomAttribute<DiagnosticAnalyzerAttribute>();
                if (attribute is null || !attribute.Languages.Contains(LanguageNames.CSharp, StringComparer.Ordinal))
                {
                    continue;
                }

                DiagnosticAnalyzer? analyzer = null;
                try
                {
                    analyzer = (DiagnosticAnalyzer?)Activator.CreateInstance(type);
                }
                catch (Exception ex) when (ex is TargetInvocationException or MissingMethodException or TypeLoadException)
                {
                    warnings.Add($"could not create {type.FullName}: {ex.InnerException?.Message ?? ex.Message}");
                }

                if (analyzer is null)
                {
                    continue;
                }

                foreach (var descriptor in analyzer.SupportedDiagnostics)
                {
                    yield return descriptor;
                }
            }
        }

        private static HashSet<string> FixableIds(Type[] types)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var type in types.Where(static t => !t.IsAbstract && typeof(CodeFixProvider).IsAssignableFrom(t)))
            {
                try
                {
                    if (Activator.CreateInstance(type) is CodeFixProvider provider)
                    {
                        ids.UnionWith(provider.FixableDiagnosticIds);
                    }
                }
                catch (Exception ex) when (ex is TargetInvocationException or MissingMethodException or TypeLoadException or FileNotFoundException)
                {
                    // a fixer that cannot be created only loses its "code fix" mark
                }
            }

            return ids;
        }
    }
}
