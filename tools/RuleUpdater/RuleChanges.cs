// <copyright file="RuleChanges.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System.Collections.Generic;

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// What <see cref="EditorConfigFile.Merge"/> changed.
    /// </summary>
    /// <param name="Added">Rules added (on, not vetted).</param>
    /// <param name="Removed">Lines removed because no analyzer ships their rule any more.</param>
    internal sealed record RuleChanges(IReadOnlyList<DiscoveredRule> Added, IReadOnlyList<RuleLine> Removed);
}
