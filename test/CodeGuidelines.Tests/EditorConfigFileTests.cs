using System;
using System.Linq;
using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class EditorConfigFileTests
    {
        private static readonly string[] Sample =
        [
            "root = true",
            string.Empty,
            "[*.cs]",
            "indent_size = 4",
            "csharp_prefer_braces = true:warning",
            string.Empty,
            "# ===== Meziantou.Analyzer Rules =====",
            "dotnet_diagnostic.MA0001.severity = warning # default: Info; Old title",
            "dotnet_diagnostic.MA0002.severity = none # reason: noisy; default: Info; Two",
            "dotnet_diagnostic.MA0003.severity = warning # not vetted; default: Info; Three",
            string.Empty,
            "# ===== StyleCop.Analyzers Rules =====",
            "dotnet_diagnostic.SA1000.severity = suggestion # default: Warning; Keywords spacing",
            string.Empty,
            "[*.g.cs]",
            "dotnet_diagnostic.CS1591.severity = none",
        ];

        [TestMethod]
        public void Parse_ReadsRulesOfTheCSharpSectionOnly()
        {
            var file = EditorConfigFile.Parse(Sample);

            Assert.AreSequenceEqual(["MA0001", "MA0002", "MA0003", "SA1000"], file.Rules.Keys.ToList());
            Assert.AreEqual("StyleCop.Analyzers", file.AnalyzerOf("SA1000"));
        }

        [TestMethod]
        public void Render_Unchanged_ReproducesTheFile()
        {
            var rendered = EditorConfigFile.Parse(Sample).Render();

            Assert.AreSequenceEqual(Sample, rendered);
        }

        [TestMethod]
        public void Merge_NewRule_IsAddedOnAndNotVettedUnderItsAnalyzer()
        {
            var file = EditorConfigFile.Parse(Sample);

            var changes = file.Merge([Rule("MA0001"), Rule("MA0002"), Rule("MA0003"), Rule("MA0004"), Rule("SA1000", "StyleCop.Analyzers")]);

            Assert.AreEqual("MA0004", changes.Added.Single().Id);
            var added = file.Rules["MA0004"];
            Assert.AreEqual("warning", added.Severity);
            Assert.IsFalse(added.Vetted);
            Assert.AreEqual("Meziantou.Analyzer", file.AnalyzerOf("MA0004"));
            var rendered = file.Render().ToList();
            Assert.IsTrue(rendered.IndexOf("dotnet_diagnostic.MA0004.severity = warning # not vetted; default: Info; MA0004 title") < rendered.IndexOf("# ===== StyleCop.Analyzers Rules ====="));
        }

        [TestMethod]
        public void Merge_StaleRule_IsRemovedAndReported()
        {
            var file = EditorConfigFile.Parse(Sample);

            var changes = file.Merge([Rule("MA0001"), Rule("MA0002"), Rule("MA0003")]);

            Assert.AreEqual("SA1000", changes.Removed.Single().Id);
            Assert.IsFalse(file.Rules.ContainsKey("SA1000"));
            Assert.IsFalse(file.Render().Any(static l => l.Contains("StyleCop", StringComparison.Ordinal)));
        }

        [TestMethod]
        public void Merge_ExistingRule_KeepsSeverityVettedAndReasonButRefreshesComment()
        {
            var file = EditorConfigFile.Parse(Sample);

            file.Merge([Rule("MA0001"), Rule("MA0002"), Rule("MA0003"), Rule("SA1000", "StyleCop.Analyzers")]);

            var kept = file.Rules["MA0002"];
            Assert.AreEqual("none", kept.Severity);
            Assert.AreEqual("noisy", kept.Reason);
            Assert.IsTrue(kept.Vetted);
            Assert.AreEqual("default: Info; MA0001 title", file.Rules["MA0001"].Comment);
            Assert.IsFalse(file.Rules["MA0003"].Vetted);
        }

        [TestMethod]
        public void Merge_KeepsOtherLinesVerbatim()
        {
            var file = EditorConfigFile.Parse(Sample);

            file.Merge([Rule("MA0001")]);

            var rendered = file.Render().ToList();
            foreach (var kept in (string[])["root = true", "indent_size = 4", "csharp_prefer_braces = true:warning", "[*.g.cs]", "dotnet_diagnostic.CS1591.severity = none"])
            {
                Assert.Contains(kept, rendered);
            }
        }

        [TestMethod]
        public void Diff_ReportsMissingAndStale()
        {
            var file = EditorConfigFile.Parse(Sample);

            var (missing, stale) = file.Diff([Rule("MA0001"), Rule("MA0002"), Rule("MA0003"), Rule("MA0009")]);

            Assert.AreSequenceEqual(["MA0009"], missing.ToList());
            Assert.AreSequenceEqual(["SA1000"], stale.ToList());
        }

        [TestMethod]
        public void Vet_ClearsEveryMarker()
        {
            var file = EditorConfigFile.Parse(Sample);

            Assert.AreEqual(1, file.Vet());

            Assert.IsTrue(file.Rules.Values.All(static r => r.Vetted));
            Assert.AreEqual(0, file.Vet());
        }

        [TestMethod]
        public void EnforcedIds_AreWarningAndErrorRulesSorted()
        {
            var file = EditorConfigFile.Parse(Sample);

            Assert.AreSequenceEqual(["MA0001", "MA0003"], file.EnforcedIds().ToList());
        }

        [TestMethod]
        public void Parse_NoCSharpSection_MergeCreatesOne()
        {
            var file = EditorConfigFile.Parse(["root = true"]);

            file.Merge([Rule("MA0001")]);

            var rendered = file.Render().ToList();
            Assert.Contains("[*.cs]", rendered);
            Assert.Contains("dotnet_diagnostic.MA0001.severity = warning # not vetted; default: Info; MA0001 title", rendered);
        }

        private static DiscoveredRule Rule(string id, string analyzer = "Meziantou.Analyzer")
            => new(id, analyzer, $"{id} title", string.Empty, "Info", HelpLink: null, HasCodeFix: false);
    }
}
