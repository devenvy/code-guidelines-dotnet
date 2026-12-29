using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DevEnvy.CodeGuidelines.Tests.TestSupport;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevEnvy.CodeGuidelines.Tests
{
    /// <summary>
    /// This repository started as a port of another organization's guidelines. Nothing naming that
    /// organization may appear in the repository or the package. The names are kept here only as
    /// SHA-256 hashes of lower-case words, so this file does not name them either.
    /// </summary>
    [TestClass]
    public sealed partial class ScrubTests
    {
        private static readonly HashSet<string> ForbiddenWordHashes = new(StringComparer.Ordinal)
        {
            "51caa8e8e0feaffe813b99a299fff21f6d8ee843872821d9427b6a617709ca6e",
            "17732ad2355a6e87d82b09c2a71ac95e80d5f7099597a7a85bf8a6214bcdf716",
            "4810125360c1f23cffe72c51023d2105a9a2a94c40641d3b9311e0befb0b5963",
            "1554eabb062dfdde916ce4c09328f163e0f6cc153e7653a8f9bfad208e0f2223",
        };

        public TestContext TestContext { get; set; } = null!;

        [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
        private static partial Regex Word { get; }

        [TestMethod]
        public void NamesAForbiddenWord_FindsAHashedWordInsideOtherText()
        {
            HashSet<string> forbidden = [Hash("contoso")];

            Assert.IsTrue(NamesAForbiddenWord("see https://github.com/Contoso/tools", forbidden));
            Assert.IsTrue(NamesAForbiddenWord("Contoso.CodeGuidelines", forbidden));
            Assert.IsFalse(NamesAForbiddenWord("contosoish", forbidden));
        }

        [TestMethod]
        public async Task TrackedFiles_NameNoOtherOrganization()
        {
            var files = await GitLsFilesAsync(this.TestContext.CancellationToken);
            Assert.IsNotEmpty(files);

            var findings = new List<string>();
            foreach (var file in files)
            {
                var path = Path.Join(RepoPaths.Root, file);
                if (File.Exists(path)
                    && (NamesAForbiddenWord(file, ForbiddenWordHashes)
                        || NamesAForbiddenWord(await File.ReadAllTextAsync(path, this.TestContext.CancellationToken), ForbiddenWordHashes)))
                {
                    findings.Add(file);
                }
            }

            Assert.IsEmpty(findings, string.Join(", ", findings));
        }

        [TestMethod]
        public async Task Package_NamesNoOtherOrganization()
        {
            await PackedPackage.FeedAsync(this.TestContext.CancellationToken);

            await using var package = await ZipFile.OpenReadAsync(PackedPackage.NupkgPath, this.TestContext.CancellationToken);
            var findings = new List<string>();
            foreach (var entry in package.Entries.Where(static e => e.Length > 0))
            {
                await using var stream = await entry.OpenAsync(this.TestContext.CancellationToken);
                using var reader = new StreamReader(stream);
                if (NamesAForbiddenWord(entry.FullName, ForbiddenWordHashes)
                    || NamesAForbiddenWord(await reader.ReadToEndAsync(this.TestContext.CancellationToken), ForbiddenWordHashes))
                {
                    findings.Add(entry.FullName);
                }
            }

            Assert.IsEmpty(findings, string.Join(", ", findings));
        }

        private static bool NamesAForbiddenWord(string text, HashSet<string> forbiddenHashes)
            => Word.Matches(text).Any(match => forbiddenHashes.Contains(Hash(match.Value.ToLowerInvariant())));

        private static string Hash(string word) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(word)));

        private static async Task<List<string>> GitLsFilesAsync(CancellationToken cancellationToken)
        {
            var start = new ProcessStartInfo("git", ["ls-files"])
            {
                WorkingDirectory = RepoPaths.Root,
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start git.");
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
    }
}
