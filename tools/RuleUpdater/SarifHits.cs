// <copyright file="SarifHits.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// Reads the findings of a build from the SARIF 2.1 logs the compiler writes ('-p:ErrorLog=...').
    /// </summary>
    internal static class SarifHits
    {
        /// <summary>
        /// Collects the findings that fail a build (level warning or error, not suppressed in source),
        /// grouped by rule.
        /// </summary>
        /// <param name="sarifFiles">SARIF 2.1 log files.</param>
        /// <param name="repoRoot">Root that locations are made relative to.</param>
        /// <param name="cancellationToken">Cancels reading.</param>
        /// <returns>Distinct 'path:line' locations per rule id, in the order they were reported.</returns>
        internal static async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> ReadAsync(IEnumerable<string> sarifFiles, string repoRoot, CancellationToken cancellationToken)
        {
            var root = repoRoot.Replace('\\', '/').TrimEnd('/') + "/";
            var hits = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in sarifFiles)
            {
                await using var stream = File.OpenRead(file);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                if (!document.RootElement.TryGetProperty("runs", out var runs))
                {
                    continue;
                }

                foreach (var run in runs.EnumerateArray())
                {
                    if (!run.TryGetProperty("results", out var results))
                    {
                        continue;
                    }

                    foreach (var result in results.EnumerateArray())
                    {
                        Add(hits, result, root);
                    }
                }
            }

            var read = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (id, locations) in hits)
            {
                read[id] = locations;
            }

            return read;
        }

        private static void Add(Dictionary<string, List<string>> hits, JsonElement result, string root)
        {
            if (!result.TryGetProperty("ruleId", out var ruleId) || ruleId.GetString() is not { } id)
            {
                return;
            }

            var level = result.TryGetProperty("level", out var levelElement) ? levelElement.GetString() : "warning";
            if (!string.Equals(level, "warning", StringComparison.Ordinal) && !string.Equals(level, "error", StringComparison.Ordinal))
            {
                return;
            }

            if (result.TryGetProperty("suppressions", out var suppressions) && suppressions.GetArrayLength() > 0)
            {
                return;
            }

            var location = Location(result, root);
            if (!hits.TryGetValue(id, out var locations))
            {
                locations = [];
                hits[id] = locations;
            }

            if (!locations.Contains(location, StringComparer.Ordinal))
            {
                locations.Add(location);
            }
        }

        private static string Location(JsonElement result, string root)
        {
            if (!result.TryGetProperty("locations", out var locations) || locations.GetArrayLength() == 0
                || !locations[0].TryGetProperty("physicalLocation", out var physical))
            {
                return "(no location)";
            }

            var path = physical.TryGetProperty("artifactLocation", out var artifact) && artifact.TryGetProperty("uri", out var uri)
                ? RelativePath(uri.GetString() ?? string.Empty, root)
                : "(no file)";
            var line = physical.TryGetProperty("region", out var region) && region.TryGetProperty("startLine", out var startLine)
                ? startLine.GetInt32().ToString(CultureInfo.InvariantCulture)
                : "?";
            return $"{path}:{line}";
        }

        private static string RelativePath(string uri, string root)
        {
            var path = uri;
            if (path.StartsWith("file:///", StringComparison.OrdinalIgnoreCase) && path.Length > 9 && path[9] == ':')
            {
                path = path["file:///".Length..];
            }
            else if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                path = path["file://".Length..];
            }

            path = Uri.UnescapeDataString(path).Replace('\\', '/');
            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? path[root.Length..] : path;
        }
    }
}
