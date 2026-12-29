using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DevEnvy.CodeGuidelines.Tests.TestSupport
{
    /// <summary>
    /// Packs the package once per test run into a local feed outside the repository.
    /// </summary>
    internal static class PackedPackage
    {
        internal const string Version = "0.0.0-test";

        private static readonly SemaphoreSlim Gate = new(1, 1);
        private static string? feed;

        internal static string RunDirectory { get; } = Path.Join(Path.GetTempPath(), "code-guidelines-tests", DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture));

        internal static string NupkgPath => Path.Join(RunDirectory, "feed", $"DevEnvy.CodeGuidelines.{Version}.nupkg");

        internal static async Task<string> FeedAsync(CancellationToken cancellationToken)
        {
            await Gate.WaitAsync(cancellationToken);
            try
            {
                if (feed is null)
                {
                    var output = Path.Join(RunDirectory, "feed");
                    var (exitCode, log) = await DotnetCli.RunAsync(
                        RepoPaths.Root,
                        cancellationToken,
                        "pack",
                        "src/CodeGuidelines/CodeGuidelines.csproj",
                        "-c",
                        "Release",
                        "-o",
                        output,
                        $"-p:Version={Version}");
                    if (exitCode != 0)
                    {
                        throw new InvalidOperationException($"dotnet pack failed:\n{log}");
                    }

                    feed = output;
                }

                return feed;
            }
            finally
            {
                Gate.Release();
            }
        }
    }
}
