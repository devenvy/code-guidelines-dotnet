using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class SarifHitsTests
    {
        private const string Sarif = """
            {
              "version": "2.1.0",
              "runs": [{
                "results": [
                  { "ruleId": "MA0215", "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/test/Corpus/A.cs" }, "region": { "startLine": 12 } } }] },
                  { "ruleId": "MA0215", "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/test/Corpus/B.cs" }, "region": { "startLine": 3 } } }] },
                  { "ruleId": "MA0215", "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/test/Corpus/B.cs" }, "region": { "startLine": 3 } } }] },
                  { "ruleId": "CA1000", "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/src/C.cs" }, "region": { "startLine": 7 } } }] },
                  { "ruleId": "IDE0001", "level": "note", "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/src/C.cs" }, "region": { "startLine": 8 } } }] },
                  { "ruleId": "CA2000", "suppressions": [{ "kind": "inSource" }], "locations": [{ "physicalLocation": { "artifactLocation": { "uri": "file:///C:/repo/src/C.cs" }, "region": { "startLine": 9 } } }] }
                ]
              }]
            }
            """;

        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task Read_GroupsDistinctLocationsPerRuleRelativeToRoot()
        {
            var path = Path.Join(this.TestContext.TestRunResultsDirectory ?? Path.GetTempPath(), "hits.sarif");
            await File.WriteAllTextAsync(path, Sarif, this.TestContext.CancellationToken);

            var hits = await SarifHits.ReadAsync([path], "C:/repo", this.TestContext.CancellationToken);

            Assert.AreSequenceEqual(["test/Corpus/A.cs:12", "test/Corpus/B.cs:3"], hits["MA0215"].ToList());
            Assert.AreSequenceEqual(["src/C.cs:7"], hits["CA1000"].ToList());
            Assert.IsFalse(hits.ContainsKey("CA2000"));
            Assert.IsFalse(hits.ContainsKey("IDE0001"));
        }
    }
}
