// <copyright file="PackageChange.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// A package whose centrally managed version changed.
    /// </summary>
    /// <param name="Name">Package id.</param>
    /// <param name="From">Previous version, or '-' when it was added.</param>
    /// <param name="To">New version, or '-' when it was removed.</param>
    internal sealed record PackageChange(string Name, string From, string To)
    {
        private const string None = "-";

        /// <summary>
        /// Compares the 'PackageVersion' items of two versions of Directory.Packages.props.
        /// </summary>
        /// <param name="older">The older file.</param>
        /// <param name="newer">The newer file.</param>
        /// <returns>Changed, added and removed packages, sorted by id.</returns>
        internal static IReadOnlyList<PackageChange> Compare(XDocument older, XDocument newer)
        {
            var before = Versions(older);
            var after = Versions(newer);
            return before.Keys.Union(after.Keys, StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .Select(name => new PackageChange(
                    name,
                    before.TryGetValue(name, out var from) ? from : None,
                    after.TryGetValue(name, out var to) ? to : None))
                .Where(static c => !string.Equals(c.From, c.To, StringComparison.Ordinal))
                .ToList();
        }

        private static Dictionary<string, string> Versions(XDocument document)
            => document.Descendants()
                .Where(static e => string.Equals(e.Name.LocalName, "PackageVersion", StringComparison.Ordinal))
                .Select(static e => (Name: (string?)e.Attribute("Include"), Version: (string?)e.Attribute("Version")))
                .Where(static p => p.Name is not null && p.Version is not null)
                .GroupBy(static p => p.Name!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(static g => g.Key, static g => g.Last().Version!, StringComparer.OrdinalIgnoreCase);
    }
}
