using System.Xml.Linq;
using DevEnvy.CodeGuidelines.RuleUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    [TestClass]
    public sealed class PackageChangeTests
    {
        [TestMethod]
        public void Compare_ReportsVersionChangesAddsAndRemovals()
        {
            var before = XDocument.Parse("""
                <Project><ItemGroup>
                  <PackageVersion Include="A" Version="1.0.0" />
                  <PackageVersion Include="B" Version="2.0.0" />
                  <PackageVersion Include="C" Version="3.0.0" />
                </ItemGroup></Project>
                """);
            var after = XDocument.Parse("""
                <Project><ItemGroup>
                  <PackageVersion Include="A" Version="1.1.0" />
                  <PackageVersion Include="B" Version="2.0.0" />
                  <PackageVersion Include="D" Version="4.0.0" />
                </ItemGroup></Project>
                """);

            var changes = PackageChange.Compare(before, after);

            Assert.AreSequenceEqual(
                [new PackageChange("A", "1.0.0", "1.1.0"), new PackageChange("C", "3.0.0", "-"), new PackageChange("D", "-", "4.0.0")],
                changes);
        }
    }
}
