using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DevEnvy.CodeGuidelines.Tests.TestSupport
{
    /// <summary>
    /// A throwaway consumer repository, outside this repository, that references the packed package the
    /// way the README tells consumers to.
    /// </summary>
    internal sealed class Consumer
    {
        internal const string CleanLibraryCode = """
            // <copyright file="Greeter.cs" company="DevEnvy">
            // Copyright (c) DevEnvy.
            // </copyright>

            namespace Consumer
            {
                /// <summary>
                /// Greets people.
                /// </summary>
                public static class Greeter
                {
                    /// <summary>
                    /// Builds a greeting.
                    /// </summary>
                    /// <param name="name">Who to greet.</param>
                    /// <returns>The greeting.</returns>
                    public static string Hello(string name)
                    {
                        return "Hello " + name;
                    }
                }
            }
            """;

        private const string TestProjectFile = """
            <Project Sdk="MSTest.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <RootNamespace>Consumer.Tests</RootNamespace>
              </PropertyGroup>
            </Project>
            """;

        private Consumer(string root)
        {
            this.Root = root;
        }

        internal string Root { get; }

        internal static async Task<Consumer> CreateAsync(string name, CancellationToken cancellationToken, string extraRootProperties = "")
        {
            var feed = await PackedPackage.FeedAsync(cancellationToken);
            var root = Path.Join(PackedPackage.RunDirectory, name);
            Directory.CreateDirectory(root);

            File.Copy(Path.Join(RepoPaths.Root, "global.json"), Path.Join(root, "global.json"));
            var globalPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
                ?? Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

            var nugetConfig = $"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="local" value="{feed}" />
                    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
                  </packageSources>
                  <packageSourceMapping>
                    <clear />
                    <packageSource key="local">
                      <package pattern="DevEnvy.CodeGuidelines" />
                    </packageSource>
                    <packageSource key="nuget.org">
                      <package pattern="*" />
                    </packageSource>
                  </packageSourceMapping>
                  <fallbackPackageFolders>
                    <add key="global" value="{globalPackages}" />
                  </fallbackPackageFolders>
                </configuration>
                """;
            await File.WriteAllTextAsync(Path.Join(root, "nuget.config"), nugetConfig, cancellationToken);

            var buildProps = $"""
                <Project>
                  <PropertyGroup>
                    <TestingExtensionsProfile>AllMicrosoft</TestingExtensionsProfile>
                    <RestorePackagesPath>$(MSBuildThisFileDirectory)packages</RestorePackagesPath>
                    {extraRootProperties}
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="DevEnvy.CodeGuidelines" Version="{PackedPackage.Version}" PrivateAssets="all" />
                  </ItemGroup>
                </Project>
                """;
            await File.WriteAllTextAsync(Path.Join(root, "Directory.Build.props"), buildProps, cancellationToken);
            return new Consumer(root);
        }

        internal static Task<(int ExitCode, string Output)> BuildAsync(string projectDirectory, string? configuration, CancellationToken cancellationToken, params string[] extraArgs)
            => DotnetCli.RunAsync(projectDirectory, cancellationToken, configuration is null ? ["build", .. extraArgs] : ["build", "-c", configuration, .. extraArgs]);

        internal async Task<string> AddLibraryAsync(string name, string code, CancellationToken cancellationToken, string extraProperties = "")
        {
            var directory = Path.Join(this.Root, name);
            Directory.CreateDirectory(directory);

            var projectFile = $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <RootNamespace>Consumer</RootNamespace>
                    {extraProperties}
                  </PropertyGroup>
                </Project>
                """;
            await File.WriteAllTextAsync(Path.Join(directory, $"{name}.csproj"), projectFile, cancellationToken);
            await File.WriteAllTextAsync(Path.Join(directory, "Greeter.cs"), code + "\n", cancellationToken);
            return directory;
        }

        internal async Task<string> AddTestProjectAsync(string name, string code, CancellationToken cancellationToken)
        {
            var directory = Path.Join(this.Root, name);
            Directory.CreateDirectory(directory);
            await File.WriteAllTextAsync(Path.Join(directory, $"{name}.csproj"), TestProjectFile, cancellationToken);
            await File.WriteAllTextAsync(Path.Join(directory, "GreeterTests.cs"), code + "\n", cancellationToken);
            return directory;
        }
    }
}
