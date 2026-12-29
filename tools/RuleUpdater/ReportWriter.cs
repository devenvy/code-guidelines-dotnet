// <copyright file="ReportWriter.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// Markdown for bot PR comments, the review PR body and release notes.
    /// </summary>
    internal static class ReportWriter
    {
        /// <summary>
        /// Marks the bot's comment so later runs edit it instead of adding another.
        /// </summary>
        internal const string Marker = "<!-- code-guidelines-rules -->";

        private const int SampleCount = 3;

        /// <summary>
        /// The comment on a Dependabot PR.
        /// </summary>
        /// <param name="diff">Rule changes against main.</param>
        /// <param name="packages">Package version changes against main.</param>
        /// <param name="hits">Findings of the corpus and repo build.</param>
        /// <param name="current">The PR's .editorconfig.</param>
        /// <param name="catalog">Rules the analyzers ship.</param>
        /// <returns>Markdown.</returns>
        internal static string Dependabot(
            RuleDiff diff,
            IReadOnlyList<PackageChange> packages,
            IReadOnlyDictionary<string, IReadOnlyList<string>> hits,
            EditorConfigFile current,
            IReadOnlyDictionary<string, DiscoveredRule> catalog)
        {
            var text = new StringBuilder();
            text.Append(Marker).Append('\n');
            text.Append("## Analyzer rules\n\n");
            text.Append("New rules are turned on and marked `not vetted`. A rule that fires below keeps this PR from merging until it is fixed or turned off.\n\n");

            Section(text, "Package versions", ["Package", "From", "To"], packages.Select(static p => new[] { p.Name, p.From, p.To }));

            Section(
                text,
                "New rules (on, not vetted)",
                ["Rule", "Analyzer", "Title", "Default", "Code fix"],
                diff.Added.Select(id => new[] { RuleLink(id, catalog), current.AnalyzerOf(id), Title(id, current, catalog), DefaultSeverity(id, catalog), CodeFix(id, catalog) }));

            Section(
                text,
                "Fires on corpus",
                ["Rule", "Hits", "Samples"],
                hits.OrderBy(static h => h.Key, StringComparer.Ordinal).Select(static h => new[]
                {
                    h.Key,
                    h.Value.Count.ToString(CultureInfo.InvariantCulture),
                    string.Join(", ", h.Value.Take(SampleCount).Select(static s => $"`{s}`")),
                }));

            Section(text, "Removed rules", ["Rule", "Analyzer", "Was"], diff.Removed.Select(static r => new[] { r.Line.Id, r.Analyzer, r.Line.Severity }));
            return text.ToString().TrimEnd() + "\n";
        }

        /// <summary>
        /// The body of the review PR.
        /// </summary>
        /// <param name="diff">The branch's rule changes against main.</param>
        /// <param name="current">The branch's .editorconfig.</param>
        /// <param name="catalog">Rules the analyzers ship.</param>
        /// <returns>Markdown.</returns>
        internal static string Review(RuleDiff diff, EditorConfigFile current, IReadOnlyDictionary<string, DiscoveredRule> catalog)
        {
            var on = diff.Vetted.Where(id => !IsOff(current, id)).ToList();
            var off = diff.Vetted.Where(id => IsOff(current, id)).ToList();

            var text = new StringBuilder();
            text.Append("Rules that arrived with analyzer updates and have not been reviewed. Merging this PR marks them vetted. ");
            text.Append("To turn one off, change its severity to `none` on this branch and add `reason: ...` to its comment.\n\n");
            text.Append(CultureInfo.InvariantCulture, $"**{on.Count} vetted on · {off.Count} vetted off · {diff.Changed.Count} changed by you**\n\n");

            Section(
                text,
                "Vetted, on",
                ["Rule", "Analyzer", "Title", "Code fix"],
                on.Select(id => new[] { RuleLink(id, catalog), current.AnalyzerOf(id), Title(id, current, catalog), CodeFix(id, catalog) }));

            Section(
                text,
                "Vetted, off",
                ["Rule", "Analyzer", "Title", "Reason"],
                off.Select(id => new[] { RuleLink(id, catalog), current.AnalyzerOf(id), Title(id, current, catalog), current.Rules[id].Reason ?? string.Empty }));

            Section(text, "Changed by you", ["Rule", "main", "This branch", "Reason"], diff.Changed.Select(static c => new[] { c.Id, c.From, c.To, c.Reason ?? string.Empty }));
            return text.ToString().TrimEnd() + "\n";
        }

        /// <summary>
        /// The rule section of release notes.
        /// </summary>
        /// <param name="diff">Rule changes since the previous release.</param>
        /// <param name="current">The released .editorconfig.</param>
        /// <param name="catalog">Rules the analyzers ship.</param>
        /// <returns>Markdown.</returns>
        internal static string Release(RuleDiff diff, EditorConfigFile current, IReadOnlyDictionary<string, DiscoveredRule> catalog)
        {
            var text = new StringBuilder();
            Section(
                text,
                "Rules added",
                ["Rule", "Analyzer", "Title", "Severity"],
                diff.Added.Select(id => new[] { RuleLink(id, catalog), current.AnalyzerOf(id), Title(id, current, catalog), current.Rules[id].Severity }));
            Section(text, "Rules changed", ["Rule", "From", "To", "Reason"], diff.Changed.Select(static c => new[] { c.Id, c.From, c.To, c.Reason ?? string.Empty }));
            Section(text, "Rules removed", ["Rule", "Analyzer", "Was"], diff.Removed.Select(static r => new[] { r.Line.Id, r.Analyzer, r.Line.Severity }));
            return text.ToString().TrimEnd() + "\n";
        }

        private static void Section(StringBuilder text, string title, IReadOnlyList<string> headers, IEnumerable<string[]> rows)
        {
            text.Append("### ").Append(title).Append("\n\n");
            var materialized = rows.ToList();
            if (materialized.Count == 0)
            {
                text.Append("None.\n\n");
                return;
            }

            text.Append("| ").AppendJoin(" | ", headers).Append(" |\n");
            text.Append('|').Append(string.Concat(headers.Select(static _ => "---|"))).Append('\n');
            foreach (var row in materialized)
            {
                text.Append("| ").AppendJoin(" | ", row.Select(Cell)).Append(" |\n");
            }

            text.Append('\n');
        }

        private static string Cell(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);

        private static string RuleLink(string id, IReadOnlyDictionary<string, DiscoveredRule> catalog)
            => catalog.TryGetValue(id, out var rule) && !string.IsNullOrWhiteSpace(rule.HelpLink) ? $"[{id}]({rule.HelpLink})" : id;

        private static string DefaultSeverity(string id, IReadOnlyDictionary<string, DiscoveredRule> catalog)
            => catalog.TryGetValue(id, out var rule) ? rule.DefaultSeverity : string.Empty;

        private static string CodeFix(string id, IReadOnlyDictionary<string, DiscoveredRule> catalog)
            => catalog.TryGetValue(id, out var rule) && rule.HasCodeFix ? "yes" : "no";

        private static string Title(string id, EditorConfigFile current, IReadOnlyDictionary<string, DiscoveredRule> catalog)
        {
            if (catalog.TryGetValue(id, out var rule))
            {
                return rule.Title;
            }

            // "default: Info; Title; description" -> "Title"
            var parts = current.Rules.TryGetValue(id, out var line) ? line.Comment.Split("; ") : [];
            return parts.Length > 1 ? parts[1] : string.Empty;
        }

        private static bool IsOff(EditorConfigFile current, string id)
            => string.Equals(current.Rules[id].Severity, "none", StringComparison.OrdinalIgnoreCase);
    }
}
