using System.IO;
using System.Threading.Tasks;
using DevEnvy.CodeGuidelines.Tests.TestSupport;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    /// <summary>
    /// Packs the package and builds fresh consumers against it, as a consumer's CI would on a clean clone.
    /// </summary>
    [TestClass]
    public sealed class PackageTests
    {
        private const string UnderscoredTestCode = """
            using Microsoft.VisualStudio.TestTools.UnitTesting;

            namespace Consumer.Tests
            {
                [TestClass]
                public sealed class GreeterTests
                {
                    [TestMethod]
                    public void Hello_Name_IsGreeted()
                    {
                        var name = "Ada";

                        Assert.AreEqual(3, name.Length);
                    }
                }
            }
            """;

        private const string PlainTestCode = """
            using Microsoft.VisualStudio.TestTools.UnitTesting;

            namespace Consumer.Tests
            {
                [TestClass]
                public sealed class GreeterTests
                {
                    [TestMethod]
                    public void Nothing_Passes()
                    {
                        var name = "Ada";

                        Assert.AreEqual(3, name.Length);
                    }
                }
            }
            """;

        private const string GuidCode = """
            // <copyright file="Greeter.cs" company="DevEnvy">
            // Copyright (c) DevEnvy.
            // </copyright>

            namespace Consumer
            {
                /// <summary>
                /// Makes ids.
                /// </summary>
                public static class Greeter
                {
                    /// <summary>
                    /// Makes an id.
                    /// </summary>
                    /// <returns>The id.</returns>
                    public static System.Guid NewId()
                    {
                        return System.Guid.NewGuid();
                    }
                }
            }
            """;

        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public async Task Library_FirstReleaseBuild_SucceedsAndWritesTheMasterEditorConfig()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.Library_FirstReleaseBuild_SucceedsAndWritesTheMasterEditorConfig), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken);

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreEqual(0, exitCode, output);
            Assert.AreEqual(
                Normalize(await File.ReadAllTextAsync(Path.Join(RepoPaths.Root, ".editorconfig"), this.TestContext.CancellationToken)),
                Normalize(await File.ReadAllTextAsync(Path.Join(project, ".editorconfig"), this.TestContext.CancellationToken)));
        }

        [TestMethod]
        public async Task TestProject_FirstReleaseBuild_HonorsRelaxationsAndWritesTestConfig()
        {
            // Underscored names and missing docs are relaxed for test projects only. Passing on the very first
            // build proves the written .editorconfig reaches the compiler before it exists at evaluation time.
            var consumer = await Consumer.CreateAsync(nameof(this.TestProject_FirstReleaseBuild_HonorsRelaxationsAndWritesTestConfig), this.TestContext.CancellationToken);
            var project = await consumer.AddTestProjectAsync("Tests", UnderscoredTestCode, this.TestContext.CancellationToken);

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreEqual(0, exitCode, output);
            Assert.Contains("Test project relaxations", await File.ReadAllTextAsync(Path.Join(project, ".editorconfig"), this.TestContext.CancellationToken));
            Assert.IsTrue(File.Exists(Path.Join(project, "bin", "Release", "net10.0", "Tests.testconfig.json")));
        }

        [TestMethod]
        [DataRow("System.Guid.NewGuid()", DisplayName = "Guid.NewGuid")]
        [DataRow("System.IO.Path.Combine(name, name)", DisplayName = "Path.Combine of two")]
        [DataRow("System.IO.Path.Combine(name, name, name)", DisplayName = "Path.Combine of three")]
        [DataRow("System.IO.Path.Combine(name, name, name, name)", DisplayName = "Path.Combine of four")]
        [DataRow("System.IO.Path.Combine(name, name, name, name, name)", DisplayName = "Path.Combine of a span")]
        [DataRow("System.IO.Path.Combine(new[] { name })", DisplayName = "Path.Combine of an array")]
        public async Task BannedApi_FailsTheReleaseBuild(string call)
        {
            var consumer = await Consumer.CreateAsync($"Banned-{call.Length}", this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync(
                "Lib",
                Consumer.CleanLibraryCode.Replace("return \"Hello \" + name;", $"return \"Hello \" + name + {call};", System.StringComparison.Ordinal),
                this.TestContext.CancellationToken);

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode);
            Assert.Contains("RS0030", output);
        }

        [TestMethod]
        public async Task NoWarnOfAnEnforcedRule_SpreadOverLinesAndCommas_FailsWithCG0002()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.NoWarnOfAnEnforcedRule_SpreadOverLinesAndCommas_FailsWithCG0002), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync(
                "Lib",
                Consumer.CleanLibraryCode,
                this.TestContext.CancellationToken,
                "<NoWarn>$(NoWarn);\n      CA2016 ,1701</NoWarn>");

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode);
            Assert.Contains("CG0002", output);
            Assert.Contains("CA2016", output);
        }

        [TestMethod]
        public async Task NoWarnOfCompilerDefaultsOnly_Passes()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.NoWarnOfCompilerDefaultsOnly_Passes), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken, "<NoWarn>$(NoWarn);1701;1702;NU1507</NoWarn>");

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreEqual(0, exitCode, output);
        }

        [TestMethod]
        public async Task TreatWarningsAsErrorsOff_FailsWithCG0002()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.TreatWarningsAsErrorsOff_FailsWithCG0002), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken, "<TreatWarningsAsErrors>false</TreatWarningsAsErrors>");

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode);
            Assert.Contains("CG0002", output);
        }

        [TestMethod]
        public async Task DebugBuild_IgnoresTheWeakeningCheck()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.DebugBuild_IgnoresTheWeakeningCheck), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken, "<NoWarn>$(NoWarn);CA2016</NoWarn><Nullable>disable</Nullable>");

            var (exitCode, output) = await Consumer.BuildAsync(project, "Debug", this.TestContext.CancellationToken);

            Assert.AreEqual(0, exitCode, output);
        }

        [TestMethod]
        public async Task CompanyNameOverride_ChangesTheExpectedFileHeader()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.CompanyNameOverride_ChangesTheExpectedFileHeader), this.TestContext.CancellationToken);
            const string Override = "<CodeGuidelinesCompanyName>Contoso</CodeGuidelinesCompanyName>";
            var contoso = await consumer.AddLibraryAsync("Contoso", Consumer.CleanLibraryCode.Replace("DevEnvy", "Contoso", System.StringComparison.Ordinal), this.TestContext.CancellationToken, Override);
            var devEnvy = await consumer.AddLibraryAsync("DevEnvyHeader", Consumer.CleanLibraryCode, this.TestContext.CancellationToken, Override);

            var (contosoExit, contosoOutput) = await Consumer.BuildAsync(contoso, "Release", this.TestContext.CancellationToken);
            var (devEnvyExit, devEnvyOutput) = await Consumer.BuildAsync(devEnvy, "Release", this.TestContext.CancellationToken);

            Assert.AreEqual(0, contosoExit, contosoOutput);
            Assert.AreNotEqual(0, devEnvyExit);
            Assert.Contains("SA1641", devEnvyOutput);
        }

        [TestMethod]
        public async Task ProjectTestConfigJson_WarnsCG0001()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.ProjectTestConfigJson_WarnsCG0001), this.TestContext.CancellationToken);
            var project = await consumer.AddTestProjectAsync("Tests", PlainTestCode, this.TestContext.CancellationToken);
            await File.WriteAllTextAsync(Path.Join(project, "testconfig.json"), "{}", this.TestContext.CancellationToken);

            var (_, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.Contains("CG0001", output);
        }

        [TestMethod]
        [DataRow("net8.0")]
        [DataRow("net9.0")]
        [DataRow("netstandard2.0")]
        public async Task OlderTargetFramework_GetsTheBundledAnalyzers(string targetFramework)
        {
            var consumer = await Consumer.CreateAsync($"Older-{targetFramework}", this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", GuidCode, this.TestContext.CancellationToken, $"<TargetFramework>{targetFramework}</TargetFramework>");

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode, output);
            Assert.Contains("RS0030", output);
        }

        [TestMethod]
        public async Task BuildWithoutConfiguration_KeepsWarningsAsWarnings()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.BuildWithoutConfiguration_KeepsWarningsAsWarnings), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", GuidCode, this.TestContext.CancellationToken);

            var (exitCode, output) = await Consumer.BuildAsync(project, configuration: null, this.TestContext.CancellationToken);

            Assert.AreEqual(0, exitCode, output);
            Assert.Contains("warning RS0030", output);
        }

        [TestMethod]
        public async Task ArtifactsOutputLayout_Builds()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.ArtifactsOutputLayout_Builds), this.TestContext.CancellationToken, "<UseArtifactsOutput>true</UseArtifactsOutput>");
            var library = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken);
            var tests = await consumer.AddTestProjectAsync("Tests", UnderscoredTestCode, this.TestContext.CancellationToken);

            var (libraryExit, libraryOutput) = await Consumer.BuildAsync(library, "Release", this.TestContext.CancellationToken);
            var (testsExit, testsOutput) = await Consumer.BuildAsync(tests, "Release", this.TestContext.CancellationToken);

            Assert.AreEqual(0, libraryExit, libraryOutput);
            Assert.AreEqual(0, testsExit, testsOutput);
        }

        [TestMethod]
        [DataRow("<NoWarn>$(NoWarn);nullable</NoWarn>", "nullable", DisplayName = "NoWarn nullable")]
        [DataRow("<NoWarn>$(NoWarn);CS8602</NoWarn>", "CS8602", DisplayName = "NoWarn of a nullable warning")]
        [DataRow("<NoWarn>$(NoWarn);ca2016</NoWarn>", "CA2016", DisplayName = "NoWarn in lower case")]
        [DataRow("<NoWarn>$(NoWarn);&#x09;CA2016</NoWarn>", "CA2016", DisplayName = "NoWarn after a tab")]
        [DataRow("<WarningsNotAsErrors>CA2016</WarningsNotAsErrors>", "WarningsNotAsErrors", DisplayName = "WarningsNotAsErrors")]
        [DataRow("<RunAnalyzers>false</RunAnalyzers>", "RunAnalyzers", DisplayName = "RunAnalyzers")]
        [DataRow("<RunAnalyzersDuringBuild>false</RunAnalyzersDuringBuild>", "RunAnalyzersDuringBuild", DisplayName = "RunAnalyzersDuringBuild")]
        [DataRow("<EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>", "EnforceCodeStyleInBuild", DisplayName = "EnforceCodeStyleInBuild")]
        [DataRow("<CodeAnalysisTreatWarningsAsErrors>false</CodeAnalysisTreatWarningsAsErrors>", "CodeAnalysisTreatWarningsAsErrors", DisplayName = "CodeAnalysisTreatWarningsAsErrors")]
        [DataRow("<AnalysisMode>Minimum</AnalysisMode>", "AnalysisMode", DisplayName = "AnalysisMode")]
        [DataRow("<Nullable>disable</Nullable>", "Nullable", DisplayName = "Nullable")]
        public async Task Weakening_FailsWithCG0002(string properties, string named)
        {
            var consumer = await Consumer.CreateAsync($"Weakening-{named}-{properties.Length}", this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken, properties);

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode, output);
            Assert.Contains("CG0002", output);
            Assert.Contains(named, output);
        }

        [TestMethod]
        public async Task HandWrittenEditorConfigInTheProject_FailsWithCG0003AndIsKept()
        {
            var consumer = await Consumer.CreateAsync(nameof(this.HandWrittenEditorConfigInTheProject_FailsWithCG0003AndIsKept), this.TestContext.CancellationToken);
            var project = await consumer.AddLibraryAsync("Lib", Consumer.CleanLibraryCode, this.TestContext.CancellationToken);
            const string HandWritten = "root = true\n\n[*.cs]\nindent_size = 2\n";
            await File.WriteAllTextAsync(Path.Join(project, ".editorconfig"), HandWritten, this.TestContext.CancellationToken);

            var (exitCode, output) = await Consumer.BuildAsync(project, "Release", this.TestContext.CancellationToken);

            Assert.AreNotEqual(0, exitCode, output);
            Assert.Contains("CG0003", output);
            Assert.AreEqual(HandWritten, await File.ReadAllTextAsync(Path.Join(project, ".editorconfig"), this.TestContext.CancellationToken));
        }

        private static string Normalize(string text) => text.Replace("\r\n", "\n", System.StringComparison.Ordinal).TrimEnd();
    }
}
