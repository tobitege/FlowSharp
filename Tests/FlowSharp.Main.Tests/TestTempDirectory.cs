using System;
using System.IO;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FlowSharp.Main.Tests
{
    internal static class TestTempDirectory
    {
        public static void DeleteIfExists(string path, string expectedPrefix)
        {
            AssertSafe(path, expectedPrefix);

            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }

        public static void AssertSafe(string path, string expectedPrefix)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(path), "Refusing to delete an empty directory path.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(expectedPrefix), "Expected temp directory prefix must be provided.");

            string fullPath = Path.GetFullPath(path);
            string tempRoot = Path.GetFullPath(Path.GetTempPath());
            string directoryName = Path.GetFileName(fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            Assert.IsTrue(
                fullPath.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase),
                "Refusing to delete a directory outside the temp root: " + fullPath);
            Assert.IsTrue(
                directoryName.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase),
                "Refusing to delete a directory without the expected test prefix: " + fullPath);
            Assert.AreNotEqual(
                tempRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                true,
                "Refusing to delete the temp root itself.");
        }
    }
}
