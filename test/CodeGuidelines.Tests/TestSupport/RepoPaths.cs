using System;
using System.IO;

namespace DevEnvy.CodeGuidelines.Tests.TestSupport
{
    internal static class RepoPaths
    {
        internal static string Root { get; } = FindRoot();

        private static string FindRoot()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Join(directory.FullName, "DevEnvy.CodeGuidelines.slnx")))
                {
                    return directory.FullName;
                }
            }

            throw new InvalidOperationException("Repository root not found.");
        }
    }
}
