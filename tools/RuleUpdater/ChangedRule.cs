// <copyright file="ChangedRule.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// A rule whose severity changed.
    /// </summary>
    /// <param name="Id">Diagnostic id.</param>
    /// <param name="From">Previous severity.</param>
    /// <param name="To">New severity.</param>
    /// <param name="Reason">Reason given on the new line, if any.</param>
    internal sealed record ChangedRule(string Id, string From, string To, string? Reason);
}
