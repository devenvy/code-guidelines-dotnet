// <copyright file="DiscoveredRule.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace DevEnvy.CodeGuidelines.RuleUpdater
{
    /// <summary>
    /// A diagnostic one of the analyzers reports, as its descriptor describes it.
    /// </summary>
    /// <param name="Id">Diagnostic id, e.g. 'CA2007'.</param>
    /// <param name="Analyzer">Assembly name of the analyzer that ships it.</param>
    /// <param name="Title">Descriptor title.</param>
    /// <param name="Description">Descriptor description, possibly empty.</param>
    /// <param name="DefaultSeverity">Severity the analyzer uses when nothing configures it.</param>
    /// <param name="HelpLink">Documentation link, when the analyzer provides one.</param>
    /// <param name="HasCodeFix">Whether a code fix for the id ships alongside the analyzer.</param>
    internal sealed record DiscoveredRule(
        string Id,
        string Analyzer,
        string Title,
        string Description,
        string DefaultSeverity,
        string? HelpLink,
        bool HasCodeFix);
}
