// <copyright file="Program.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// Keeps the master .editorconfig in line with the rules the analyzers ship, and writes the markdown
    /// the bot workflows post.
    /// </summary>
    internal static class Program
    {
        private const string Usage = """
            usage: dotnet run --project tools/RuleUpdater -- <command>

              add       add rules the analyzers ship (on, not vetted), remove rules they no longer ship
              verify    exit 1 when a rule is missing or stale, or enforced-rules.txt is out of date
              vet       mark every rule vetted
              report dependabot --base-editorconfig <file> --base-packages <file> [--sarif <dir>] --out <file>
              report review     --base-editorconfig <file> --out <file>
              report release    --base-editorconfig <file> --out <file>
            """;

        private static async Task<int> Main(string[] args)
        {
            // Ctrl+C ends the process; nothing here needs a graceful stop.
            var cancellationToken = CancellationToken.None;

            try
            {
                var paths = RepoPaths.Find(AppContext.BaseDirectory);
                return args switch
                {
                    ["add"] => await AddAsync(paths, cancellationToken).ConfigureAwait(false),
                    ["verify"] => await VerifyAsync(paths, cancellationToken).ConfigureAwait(false),
                    ["vet"] => await VetAsync(paths, cancellationToken).ConfigureAwait(false),
                    ["report", var kind, .. var options] => await ReportAsync(paths, kind, Options(options), cancellationToken).ConfigureAwait(false),
                    _ => await FailAsync(Usage).ConfigureAwait(false),
                };
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or ArgumentException)
            {
                return await FailAsync(ex.Message).ConfigureAwait(false);
            }
        }

        private static async Task<int> AddAsync(RepoPaths paths, CancellationToken cancellationToken)
        {
            var file = await ReadAsync(paths.EditorConfig, cancellationToken).ConfigureAwait(false);
            var changes = file.Merge(await DiscoverAsync(paths, cancellationToken).ConfigureAwait(false));
            foreach (var rule in changes.Added)
            {
                await Console.Out.WriteLineAsync($"[NEW] {rule.Id} ({rule.Analyzer}): {rule.Title}").ConfigureAwait(false);
            }

            foreach (var rule in changes.Removed)
            {
                await Console.Out.WriteLineAsync($"[REMOVED] {rule.Id}").ConfigureAwait(false);
            }

            await WriteAsync(paths, file, cancellationToken).ConfigureAwait(false);
            await Console.Out.WriteLineAsync($"{changes.Added.Count} added, {changes.Removed.Count} removed.").ConfigureAwait(false);
            return 0;
        }

        private static async Task<int> VerifyAsync(RepoPaths paths, CancellationToken cancellationToken)
        {
            var file = await ReadAsync(paths.EditorConfig, cancellationToken).ConfigureAwait(false);
            var (missing, stale) = file.Diff(await DiscoverAsync(paths, cancellationToken).ConfigureAwait(false));
            var enforced = File.Exists(paths.EnforcedRules) ? await File.ReadAllLinesAsync(paths.EnforcedRules, cancellationToken).ConfigureAwait(false) : [];
            var enforcedInSync = enforced.SequenceEqual(file.EnforcedIds(), StringComparer.Ordinal);

            foreach (var id in missing)
            {
                await Console.Error.WriteLineAsync($"missing: {id}").ConfigureAwait(false);
            }

            foreach (var id in stale)
            {
                await Console.Error.WriteLineAsync($"stale: {id}").ConfigureAwait(false);
            }

            if (!enforcedInSync)
            {
                await Console.Error.WriteLineAsync("enforced-rules.txt does not match the .editorconfig").ConfigureAwait(false);
            }

            if (missing.Count > 0 || stale.Count > 0 || !enforcedInSync)
            {
                await Console.Error.WriteLineAsync("Run 'dotnet run --project tools/RuleUpdater -- add' to update.").ConfigureAwait(false);
                return 1;
            }

            await Console.Out.WriteLineAsync($"All {file.Rules.Count} rules are listed.").ConfigureAwait(false);
            return 0;
        }

        private static async Task<int> VetAsync(RepoPaths paths, CancellationToken cancellationToken)
        {
            var file = await ReadAsync(paths.EditorConfig, cancellationToken).ConfigureAwait(false);
            var count = file.Vet();
            await WriteAsync(paths, file, cancellationToken).ConfigureAwait(false);
            await Console.Out.WriteLineAsync($"{count} rules marked vetted.").ConfigureAwait(false);
            return 0;
        }

        private static async Task<int> ReportAsync(RepoPaths paths, string kind, Dictionary<string, string> options, CancellationToken cancellationToken)
        {
            var current = await ReadAsync(paths.EditorConfig, cancellationToken).ConfigureAwait(false);
            var older = await ReadAsync(Required(options, "base-editorconfig"), cancellationToken).ConfigureAwait(false);
            var diff = RuleDiff.Compare(older, current);
            var catalog = (await DiscoverAsync(paths, cancellationToken).ConfigureAwait(false)).ToDictionary(static r => r.Id, StringComparer.OrdinalIgnoreCase);

            string markdown;
            switch (kind)
            {
                case "dependabot":
                    var packages = PackageChange.Compare(
                        await LoadXmlAsync(Required(options, "base-packages"), cancellationToken).ConfigureAwait(false),
                        await LoadXmlAsync(paths.Packages, cancellationToken).ConfigureAwait(false));
                    var sarif = options.TryGetValue("sarif", out var directory) && Directory.Exists(directory)
                        ? Directory.EnumerateFiles(directory, "*.sarif", SearchOption.AllDirectories)
                        : [];
                    var hits = await SarifHits.ReadAsync(sarif, paths.Root, cancellationToken).ConfigureAwait(false);
                    markdown = ReportWriter.Dependabot(diff, packages, hits, current, catalog);
                    break;
                case "review":
                    markdown = ReportWriter.Review(diff, current, catalog);
                    break;
                case "release":
                    markdown = ReportWriter.Release(diff, current, catalog);
                    break;
                default:
                    return await FailAsync(Usage).ConfigureAwait(false);
            }

            await File.WriteAllTextAsync(Required(options, "out"), markdown, cancellationToken).ConfigureAwait(false);
            return 0;
        }

        private static Task<IReadOnlyList<DiscoveredRule>> DiscoverAsync(RepoPaths paths, CancellationToken cancellationToken)
            => AnalyzerCatalog.DiscoverAsync(paths.DiscoveryProject, Console.Error, cancellationToken);

        private static async Task<EditorConfigFile> ReadAsync(string path, CancellationToken cancellationToken)
            => EditorConfigFile.Parse(await File.ReadAllLinesAsync(path, cancellationToken).ConfigureAwait(false));

        private static async Task<XDocument> LoadXmlAsync(string path, CancellationToken cancellationToken)
        {
            await using var stream = File.OpenRead(path);
            return await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken).ConfigureAwait(false);
        }

        private static async Task WriteAsync(RepoPaths paths, EditorConfigFile file, CancellationToken cancellationToken)
        {
            await File.WriteAllTextAsync(paths.EditorConfig, string.Join('\n', file.Render()) + "\n", cancellationToken).ConfigureAwait(false);
            await File.WriteAllTextAsync(paths.EnforcedRules, string.Join('\n', file.EnforcedIds()) + "\n", cancellationToken).ConfigureAwait(false);
        }

        private static Dictionary<string, string> Options(string[] args)
        {
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i + 1 < args.Length; i += 2)
            {
                if (!args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Unexpected argument '{args[i]}'.\n{Usage}");
                }

                options[args[i][2..]] = args[i + 1];
            }

            return options;
        }

        private static string Required(Dictionary<string, string> options, string name)
            => options.TryGetValue(name, out var value) ? value : throw new ArgumentException($"--{name} is required.\n{Usage}");

        private static async Task<int> FailAsync(string message)
        {
            await Console.Error.WriteLineAsync(message).ConfigureAwait(false);
            return 1;
        }
    }
}
