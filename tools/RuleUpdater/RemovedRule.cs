// <copyright file="RemovedRule.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// A rule line that was removed.
    /// </summary>
    /// <param name="Line">The removed line.</param>
    /// <param name="Analyzer">The analyzer group it was listed under.</param>
    internal sealed record RemovedRule(RuleLine Line, string Analyzer);
}
