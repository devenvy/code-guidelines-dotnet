// <copyright file="EditorConfigFile.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// The master .editorconfig: the rule lines of its '[*.cs]' section, grouped by analyzer, and
    /// every other line kept as written.
    /// </summary>
    internal sealed partial class EditorConfigFile
    {
        private const string CSharpSection = "[*.cs]";
        private const string OtherGroup = "Other";

        private readonly List<string> before;
        private readonly List<string> options;
        private readonly List<string> after;
        private readonly Dictionary<string, RuleLine> rules;
        private readonly Dictionary<string, string> analyzers;

        private EditorConfigFile(List<string> before, List<string> options, List<string> after, Dictionary<string, RuleLine> rules, Dictionary<string, string> analyzers)
        {
            this.before = before;
            this.options = options;
            this.after = after;
            this.rules = rules;
            this.analyzers = analyzers;
        }

        /// <summary>
        /// Gets the rule lines of the '[*.cs]' section by id.
        /// </summary>
        internal IReadOnlyDictionary<string, RuleLine> Rules => this.rules;

        [GeneratedRegex(@"^\s*\[.*\]\s*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
        private static partial Regex SectionHeader { get; }

        [GeneratedRegex(@"^#\s*=====\s*(.+?)\s+Rules\s*=====\s*$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
        private static partial Regex GroupHeader { get; }

        /// <summary>
        /// Parses the file.
        /// </summary>
        /// <param name="lines">Lines of the file.</param>
        /// <returns>The parsed file.</returns>
        internal static EditorConfigFile Parse(IReadOnlyList<string> lines)
        {
            var start = -1;
            for (var i = 0; i < lines.Count; i++)
            {
                if (string.Equals(lines[i].Trim(), CSharpSection, StringComparison.OrdinalIgnoreCase))
                {
                    start = i;
                    break;
                }
            }

            var parsedBefore = new List<string>();
            var parsedOptions = new List<string>();
            var parsedAfter = new List<string>();
            var parsedRules = new Dictionary<string, RuleLine>(StringComparer.OrdinalIgnoreCase);
            var parsedAnalyzers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (start < 0)
            {
                parsedBefore.AddRange(lines);
                parsedBefore.Add(string.Empty);
                parsedBefore.Add(CSharpSection);
                return new EditorConfigFile(parsedBefore, parsedOptions, parsedAfter, parsedRules, parsedAnalyzers);
            }

            parsedBefore.AddRange(lines.Take(start + 1));
            var group = OtherGroup;
            var index = start + 1;
            for (; index < lines.Count && !SectionHeader.IsMatch(lines[index]); index++)
            {
                var line = lines[index];
                var header = GroupHeader.Match(line);
                if (header.Success)
                {
                    group = header.Groups[1].Value.Trim();
                }
                else if (RuleLine.TryParse(line, out var rule))
                {
                    parsedRules[rule.Id] = rule;
                    parsedAnalyzers[rule.Id] = group;
                }
                else if (line.Length > 0 || (parsedOptions.Count > 0 && parsedOptions[^1].Length > 0))
                {
                    parsedOptions.Add(line);
                }
            }

            while (parsedOptions.Count > 0 && parsedOptions[^1].Length == 0)
            {
                parsedOptions.RemoveAt(parsedOptions.Count - 1);
            }

            parsedAfter.AddRange(lines.Skip(index));
            return new EditorConfigFile(parsedBefore, parsedOptions, parsedAfter, parsedRules, parsedAnalyzers);
        }

        /// <summary>
        /// Gets the analyzer group a rule is listed under.
        /// </summary>
        /// <param name="id">Diagnostic id.</param>
        /// <returns>The analyzer name, or 'Other'.</returns>
        internal string AnalyzerOf(string id) => this.analyzers.TryGetValue(id, out var analyzer) ? analyzer : OtherGroup;

        /// <summary>
        /// Brings the rule lines in line with the rules the analyzers ship: new rules are added on and
        /// not vetted, rules no analyzer ships are removed, and the generated comments are refreshed.
        /// Severity, vetted state and reason of existing rules are kept.
        /// </summary>
        /// <param name="discovered">Every rule the analyzers ship.</param>
        /// <returns>The rules added and removed.</returns>
        internal RuleChanges Merge(IReadOnlyList<DiscoveredRule> discovered)
        {
            var added = new List<DiscoveredRule>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rule in discovered)
            {
                if (!seen.Add(rule.Id))
                {
                    continue;
                }

                if (this.rules.TryGetValue(rule.Id, out var existing))
                {
                    this.rules[rule.Id] = existing with { Comment = RuleLine.FromDiscovered(rule, existing.Severity, existing.Vetted, existing.Reason).Comment };
                }
                else
                {
                    this.rules[rule.Id] = RuleLine.FromDiscovered(rule, "warning", vetted: false, reason: null);
                    added.Add(rule);
                }

                this.analyzers[rule.Id] = rule.Analyzer;
            }

            var removed = this.rules.Values.Where(r => !seen.Contains(r.Id)).OrderBy(static r => r.Id, StringComparer.Ordinal).ToList();
            foreach (var rule in removed)
            {
                this.rules.Remove(rule.Id);
                this.analyzers.Remove(rule.Id);
            }

            return new RuleChanges(added, removed);
        }

        /// <summary>
        /// Compares the rule lines with the rules the analyzers ship, without changing anything.
        /// </summary>
        /// <param name="discovered">Every rule the analyzers ship.</param>
        /// <returns>Ids with no line, and lines whose rule no analyzer ships.</returns>
        internal (IReadOnlyList<string> Missing, IReadOnlyList<string> Stale) Diff(IReadOnlyList<DiscoveredRule> discovered)
        {
            var ids = new HashSet<string>(discovered.Select(static d => d.Id), StringComparer.OrdinalIgnoreCase);
            var missing = ids.Where(id => !this.rules.ContainsKey(id)).Order(StringComparer.Ordinal).ToList();
            var stale = this.rules.Keys.Where(id => !ids.Contains(id)).Order(StringComparer.Ordinal).ToList();
            return (missing, stale);
        }

        /// <summary>
        /// Marks every rule as vetted.
        /// </summary>
        /// <returns>How many rules were not vetted.</returns>
        internal int Vet()
        {
            var pending = this.rules.Values.Where(static r => !r.Vetted).ToList();
            foreach (var rule in pending)
            {
                this.rules[rule.Id] = rule with { Vetted = true };
            }

            return pending.Count;
        }

        /// <summary>
        /// Gets the ids of rules that fail a build: severity 'warning' or 'error'.
        /// </summary>
        /// <returns>The ids, sorted ordinally.</returns>
        internal IReadOnlyList<string> EnforcedIds()
            => this.rules.Values
                .Where(static r => string.Equals(r.Severity, "warning", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(r.Severity, "error", StringComparison.OrdinalIgnoreCase))
                .Select(static r => r.Id)
                .Order(StringComparer.Ordinal)
                .ToList();

        /// <summary>
        /// Renders the file: everything before '[*.cs]', its other lines, the rules grouped by
        /// analyzer and sorted by id, then everything after.
        /// </summary>
        /// <returns>Lines of the file.</returns>
        internal IReadOnlyList<string> Render()
        {
            var lines = new List<string>(this.before);
            lines.AddRange(this.options);
            if (this.options.Count > 0 && this.rules.Count > 0)
            {
                lines.Add(string.Empty);
            }

            var groups = this.rules.Values
                .GroupBy(r => this.AnalyzerOf(r.Id), StringComparer.Ordinal)
                .OrderBy(static g => g.Key, StringComparer.Ordinal);
            foreach (var group in groups)
            {
                lines.Add($"# ===== {group.Key} Rules =====");
                lines.AddRange(group.OrderBy(static r => r.Id, StringComparer.OrdinalIgnoreCase).Select(static r => r.Format()));
                lines.Add(string.Empty);
            }

            if (this.after.Count == 0)
            {
                while (lines.Count > 0 && lines[^1].Length == 0)
                {
                    lines.RemoveAt(lines.Count - 1);
                }
            }

            lines.AddRange(this.after);
            return lines;
        }
    }
}
