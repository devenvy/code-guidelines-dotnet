using System.Collections.Generic;
using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class ReportWriterTests
    {
        private static readonly EditorConfigFile Before = EditorConfigFile.Parse(
        [
            "[*.cs]",
            "# ===== Meziantou.Analyzer Rules =====",
            "dotnet_diagnostic.MA0001.severity = warning # not vetted; default: Info; One",
            "dotnet_diagnostic.MA0002.severity = warning # default: Info; Two",
            "dotnet_diagnostic.MA0003.severity = none # not vetted; default: Info; Three",
        ]);

        private static readonly EditorConfigFile After = EditorConfigFile.Parse(
        [
            "[*.cs]",
            "# ===== Meziantou.Analyzer Rules =====",
            "dotnet_diagnostic.MA0001.severity = warning # default: Info; One",
            "dotnet_diagnostic.MA0003.severity = none # default: Info; Three",
            "dotnet_diagnostic.MA0009.severity = warning # not vetted; default: Info; Nine | piped",
        ]);

        private static readonly Dictionary<string, DiscoveredRule> Catalog = new()
        {
            ["MA0001"] = new("MA0001", "Meziantou.Analyzer", "One", string.Empty, "Info", "https://example.test/MA0001", HasCodeFix: true),
            ["MA0003"] = new("MA0003", "Meziantou.Analyzer", "Three", string.Empty, "Info", HelpLink: null, HasCodeFix: false),
            ["MA0009"] = new("MA0009", "Meziantou.Analyzer", "Nine | piped", string.Empty, "Info", "https://example.test/MA0009", HasCodeFix: true),
        };

        [TestMethod]
        public void Dependabot_ListsPackagesNewRulesHitsAndRemovals()
        {
            var hits = new Dictionary<string, IReadOnlyList<string>> { ["MA0009"] = ["test/Corpus/A.cs:1", "test/Corpus/B.cs:2", "test/Corpus/C.cs:3", "test/Corpus/D.cs:4"] };

            var md = ReportWriter.Dependabot(RuleDiff.Compare(Before, After), [new PackageChange("Meziantou.Analyzer", "3.0.1", "3.0.2")], hits, After, Catalog);

            Assert.StartsWith(ReportWriter.Marker, md);
            Assert.Contains("| Meziantou.Analyzer | 3.0.1 | 3.0.2 |", md);
            Assert.Contains("### New rules (on, not vetted)", md);
            Assert.Contains("| [MA0009](https://example.test/MA0009) | Meziantou.Analyzer | Nine \\| piped | Info | yes |", md);
            Assert.Contains("### Fires on corpus", md);
            Assert.Contains("| MA0009 | 4 | `test/Corpus/A.cs:1`, `test/Corpus/B.cs:2`, `test/Corpus/C.cs:3` |", md);
            Assert.Contains("### Removed rules", md);
            Assert.Contains("| MA0002 | Meziantou.Analyzer | warning |", md);
        }

        [TestMethod]
        public void Dependabot_EmptySections_SayNone()
        {
            var md = ReportWriter.Dependabot(RuleDiff.Compare(After, After), [], new Dictionary<string, IReadOnlyList<string>>(), After, Catalog);

            Assert.Contains("### New rules (on, not vetted)\n\nNone.", md);
            Assert.Contains("### Fires on corpus\n\nNone.", md);
            Assert.Contains("### Removed rules\n\nNone.", md);
        }

        [TestMethod]
        public void Review_SummarisesVettedOnOffAndChanges()
        {
            var md = ReportWriter.Review(RuleDiff.Compare(Before, After), After, Catalog);

            Assert.Contains("**1 vetted on · 1 vetted off · 0 changed by you**", md);
            Assert.Contains("### Vetted, on", md);
            Assert.Contains("| [MA0001](https://example.test/MA0001) | Meziantou.Analyzer | One | yes |", md);
            Assert.Contains("### Vetted, off", md);
            Assert.Contains("| MA0003 | Meziantou.Analyzer | Three |  |", md);
            Assert.Contains("### Changed by you\n\nNone.", md);
        }

        [TestMethod]
        public void Release_ListsAddedChangedAndRemoved()
        {
            var md = ReportWriter.Release(RuleDiff.Compare(Before, After), After, Catalog);

            Assert.Contains("### Rules added", md);
            Assert.Contains("MA0009", md);
            Assert.Contains("### Rules changed\n\nNone.", md);
            Assert.Contains("### Rules removed", md);
            Assert.Contains("MA0002", md);
        }
    }
}
