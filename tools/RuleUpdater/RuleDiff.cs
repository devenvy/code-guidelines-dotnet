// <copyright file="RuleDiff.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Linq;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// The difference in rule lines between two versions of the master .editorconfig.
    /// </summary>
    /// <param name="Added">Ids only the newer version has.</param>
    /// <param name="Removed">Lines only the older version has.</param>
    /// <param name="Changed">Rules whose severity changed.</param>
    /// <param name="Vetted">Ids that lost the 'not vetted' marker.</param>
    internal sealed record RuleDiff(
        IReadOnlyList<string> Added,
        IReadOnlyList<RemovedRule> Removed,
        IReadOnlyList<ChangedRule> Changed,
        IReadOnlyList<string> Vetted)
    {
        /// <summary>
        /// Compares two versions of the file.
        /// </summary>
        /// <param name="older">The older version, e.g. the one on main.</param>
        /// <param name="newer">The newer version.</param>
        /// <returns>The difference.</returns>
        internal static RuleDiff Compare(EditorConfigFile older, EditorConfigFile newer)
        {
            var added = newer.Rules.Keys.Where(id => !older.Rules.ContainsKey(id)).Order(StringComparer.Ordinal).ToList();
            var removed = older.Rules.Values
                .Where(r => !newer.Rules.ContainsKey(r.Id))
                .OrderBy(static r => r.Id, StringComparer.Ordinal)
                .Select(r => new RemovedRule(r, older.AnalyzerOf(r.Id)))
                .ToList();

            var changed = new List<ChangedRule>();
            var vetted = new List<string>();
            foreach (var rule in newer.Rules.Values.OrderBy(static r => r.Id, StringComparer.Ordinal))
            {
                if (!older.Rules.TryGetValue(rule.Id, out var previous))
                {
                    continue;
                }

                if (!string.Equals(previous.Severity, rule.Severity, StringComparison.OrdinalIgnoreCase))
                {
                    changed.Add(new ChangedRule(rule.Id, previous.Severity, rule.Severity, rule.Reason));
                }

                if (!previous.Vetted && rule.Vetted)
                {
                    vetted.Add(rule.Id);
                }
            }

            return new RuleDiff(added, removed, changed, vetted);
        }
    }
}
