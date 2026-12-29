using System.Linq;
using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class RuleDiffTests
    {
        [TestMethod]
        public void Compare_FindsAddedRemovedChangedAndVetted()
        {
            var before = EditorConfigFile.Parse(
            [
                "[*.cs]",
                "# ===== A Rules =====",
                "dotnet_diagnostic.A1.severity = warning # not vetted; default: Info; one",
                "dotnet_diagnostic.A2.severity = warning # default: Info; two",
                "dotnet_diagnostic.A3.severity = none # not vetted; default: Info; three",
                "dotnet_diagnostic.A4.severity = warning # default: Info; four",
            ]);
            var after = EditorConfigFile.Parse(
            [
                "[*.cs]",
                "# ===== A Rules =====",
                "dotnet_diagnostic.A1.severity = warning # default: Info; one",
                "dotnet_diagnostic.A2.severity = none # reason: too noisy; default: Info; two",
                "dotnet_diagnostic.A3.severity = none # default: Info; three",
                "dotnet_diagnostic.A5.severity = warning # not vetted; default: Info; five",
            ]);

            var diff = RuleDiff.Compare(before, after);

            Assert.AreSequenceEqual(["A5"], diff.Added.ToList());
            Assert.AreEqual("A4", diff.Removed.Single().Line.Id);
            Assert.AreEqual("A", diff.Removed.Single().Analyzer);
            var changed = diff.Changed.Single();
            Assert.AreEqual(("A2", "warning", "none", "too noisy"), (changed.Id, changed.From, changed.To, changed.Reason));
            Assert.AreSequenceEqual(["A1", "A3"], diff.Vetted.ToList());
        }
    }
}
