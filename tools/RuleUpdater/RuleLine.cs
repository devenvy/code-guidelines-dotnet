// <copyright file="RuleLine.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// One 'dotnet_diagnostic.ID.severity' line of the master .editorconfig.
    /// </summary>
    /// <remarks>
    /// The comment holds, in order: an optional 'not vetted' marker, an optional
    /// 'reason: ...' that a human wrote, and the generated 'default: ...; title; description'.
    /// </remarks>
    /// <param name="Id">Diagnostic id.</param>
    /// <param name="Severity">Configured severity.</param>
    /// <param name="Vetted">False while the rule carries the 'not vetted' marker.</param>
    /// <param name="Reason">Human-written reason, if any.</param>
    /// <param name="Comment">Generated description of the rule.</param>
    internal sealed partial record RuleLine(string Id, string Severity, bool Vetted, string? Reason, string Comment)
    {
        /// <summary>
        /// Marker for a rule that arrived automatically and nobody has reviewed yet.
        /// </summary>
        internal const string NotVettedMarker = "not vetted";

        private const string ReasonPrefix = "reason: ";
        private const string DefaultPart = "; default:";

        [GeneratedRegex(@"^dotnet_diagnostic\.([A-Za-z0-9_]+)\.severity\s*=\s*(\w+)\s*(?:#(.*))?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
        private static partial Regex LinePattern { get; }

        /// <summary>
        /// Parses a severity line.
        /// </summary>
        /// <param name="line">A line of the .editorconfig.</param>
        /// <param name="rule">The parsed rule, when the line is a severity line.</param>
        /// <returns>True when the line is a severity line.</returns>
        internal static bool TryParse(string line, [NotNullWhen(true)] out RuleLine? rule)
        {
            var match = LinePattern.Match(line);
            if (!match.Success)
            {
                rule = null;
                return false;
            }

            var comment = match.Groups[3].Value.Trim();
            var vetted = true;
            if (comment.StartsWith(NotVettedMarker, StringComparison.Ordinal))
            {
                vetted = false;
                comment = comment[NotVettedMarker.Length..].TrimStart().TrimStart(';').TrimStart();
            }

            string? reason = null;
            if (comment.StartsWith(ReasonPrefix, StringComparison.Ordinal))
            {
                var end = comment.IndexOf(DefaultPart, StringComparison.Ordinal);
                reason = (end < 0 ? comment[ReasonPrefix.Length..] : comment[ReasonPrefix.Length..end]).Trim();
                comment = end < 0 ? string.Empty : comment[(end + 2)..].Trim();
            }

            rule = new RuleLine(match.Groups[1].Value, match.Groups[2].Value, vetted, reason, comment);
            return true;
        }

        /// <summary>
        /// Builds a line for a discovered rule.
        /// </summary>
        /// <param name="rule">The discovered rule.</param>
        /// <param name="severity">Severity to configure.</param>
        /// <param name="vetted">Whether the rule has been reviewed.</param>
        /// <param name="reason">Human-written reason, if any.</param>
        /// <returns>The line.</returns>
        internal static RuleLine FromDiscovered(DiscoveredRule rule, string severity, bool vetted, string? reason)
        {
            var title = SingleLine(rule.Title);
            var description = SingleLine(rule.Description);
            var comment = $"default: {rule.DefaultSeverity}; {title}";
            if (description.Length > 0 && !string.Equals(description, title, StringComparison.Ordinal))
            {
                comment += $"; {description}";
            }

            return new RuleLine(rule.Id, severity, vetted, reason, comment);
        }

        /// <summary>
        /// Formats the line as it is written to the .editorconfig.
        /// </summary>
        /// <returns>The line.</returns>
        internal string Format()
        {
            var parts = new List<string>(3);
            if (!this.Vetted)
            {
                parts.Add(NotVettedMarker);
            }

            if (!string.IsNullOrWhiteSpace(this.Reason))
            {
                parts.Add(ReasonPrefix + SingleLine(this.Reason));
            }

            if (this.Comment.Length > 0)
            {
                parts.Add(this.Comment);
            }

            var line = $"dotnet_diagnostic.{this.Id}.severity = {this.Severity}";
            return parts.Count == 0 ? line : $"{line} # {string.Join("; ", parts)}";
        }

        private static string SingleLine(string text)
            => text.Replace("\r\n", " ", StringComparison.Ordinal)
                .Replace('\n', ' ')
                .Replace('\r', ' ')
                .Trim();
    }
}
