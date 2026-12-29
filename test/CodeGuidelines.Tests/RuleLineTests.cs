using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class RuleLineTests
    {
        [TestMethod]
        public void TryParse_NotVettedWithReason_ReadsEveryPart()
        {
            Assert.IsTrue(RuleLine.TryParse(
                "dotnet_diagnostic.CA2007.severity = none # not vetted; reason: no sync context; default: Warning; Do not directly await a Task",
                out var rule));

            Assert.AreEqual("CA2007", rule.Id);
            Assert.AreEqual("none", rule.Severity);
            Assert.IsFalse(rule.Vetted);
            Assert.AreEqual("no sync context", rule.Reason);
            Assert.AreEqual("default: Warning; Do not directly await a Task", rule.Comment);
        }

        [TestMethod]
        public void TryParse_PlainComment_IsVettedWithoutReason()
        {
            Assert.IsTrue(RuleLine.TryParse("dotnet_diagnostic.SA1101.severity = warning # default: Warning; Prefix local calls with this", out var rule));

            Assert.IsTrue(rule.Vetted);
            Assert.IsNull(rule.Reason);
            Assert.AreEqual("warning", rule.Severity);
        }

        [TestMethod]
        public void TryParse_NoComment_Parses()
        {
            Assert.IsTrue(RuleLine.TryParse("dotnet_diagnostic.IDE0055.severity=error", out var rule));

            Assert.AreEqual("IDE0055", rule.Id);
            Assert.AreEqual("error", rule.Severity);
            Assert.AreEqual(string.Empty, rule.Comment);
        }

        [TestMethod]
        public void TryParse_OptionLine_ReturnsFalse()
            => Assert.IsFalse(RuleLine.TryParse("csharp_prefer_braces = true:warning", out _));

        [TestMethod]
        public void Format_TitleWithSemicolonAndHash_RoundTrips()
        {
            var discovered = new DiscoveredRule("MA0001", "Meziantou.Analyzer", "Use a; b # c", "Line one\r\nline two", "Info", HelpLink: null, HasCodeFix: true);
            var line = RuleLine.FromDiscovered(discovered, "warning", vetted: true, reason: "keep it");

            Assert.IsTrue(RuleLine.TryParse(line.Format(), out var parsed));

            Assert.AreEqual("warning", parsed.Severity);
            Assert.IsTrue(parsed.Vetted);
            Assert.AreEqual("keep it", parsed.Reason);
            Assert.AreEqual("default: Info; Use a; b # c; Line one line two", parsed.Comment);
        }

        [TestMethod]
        public void Format_NotVetted_PutsMarkerFirst()
        {
            var discovered = new DiscoveredRule("MA0002", "Meziantou.Analyzer", "Title", string.Empty, "Warning", HelpLink: null, HasCodeFix: false);

            var text = RuleLine.FromDiscovered(discovered, "warning", vetted: false, reason: null).Format();

            Assert.AreEqual("dotnet_diagnostic.MA0002.severity = warning # not vetted; default: Warning; Title", text);
        }

        [TestMethod]
        public void FromDiscovered_DescriptionSameAsTitle_IsNotRepeated()
        {
            var discovered = new DiscoveredRule("CA1000", "NetAnalyzers", "Same", "Same", "Hidden", HelpLink: null, HasCodeFix: false);

            Assert.AreEqual("default: Hidden; Same", RuleLine.FromDiscovered(discovered, "none", vetted: true, reason: null).Comment);
        }
    }
}
