// <copyright file="RepoPaths.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.IO;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// Locations of the files the tool reads and writes.
    /// </summary>
    /// <param name="Root">Repository root.</param>
    internal sealed record RepoPaths(string Root)
    {
        private const string SolutionFile = "DevEnvy.CodeGuidelines.slnx";

        /// <summary>
        /// Gets the master .editorconfig.
        /// </summary>
        internal string EditorConfig => Path.Join(this.Root, ".editorconfig");

        /// <summary>
        /// Gets the list of enforced rule ids the weakening check reads.
        /// </summary>
        internal string EnforcedRules => Path.Join(this.Root, "src", "CodeGuidelines", "buildTransitive", "enforced-rules.txt");

        /// <summary>
        /// Gets the central package versions file.
        /// </summary>
        internal string Packages => Path.Join(this.Root, "Directory.Packages.props");

        /// <summary>
        /// Gets the project that references every analyzer.
        /// </summary>
        internal string DiscoveryProject => Path.Join(this.Root, "tools", "RuleDiscovery", "RuleDiscovery.csproj");

        /// <summary>
        /// Finds the repository root: the closest directory at or above <paramref name="start"/> that holds
        /// the solution file.
        /// </summary>
        /// <param name="start">Directory to search from.</param>
        /// <returns>The paths.</returns>
        internal static RepoPaths Find(string start)
        {
            for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Join(directory.FullName, SolutionFile)))
                {
                    return new RepoPaths(directory.FullName);
                }
            }

            throw new InvalidOperationException($"No {SolutionFile} found at or above {start}.");
        }
    }
}
