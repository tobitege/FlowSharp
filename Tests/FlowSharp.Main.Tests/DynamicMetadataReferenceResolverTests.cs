using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FlowSharp.Main.Tests
{
    [TestClass]
    public class DynamicMetadataReferenceResolverTests
    {
        private const string TempDirectoryPrefix = "flowsharp-ref-tests-";

        private static readonly string[] CompilerTypeNames =
        {
            "FlowSharpCodeCompilerService.FlowSharpCodeCompilerService, FlowSharpCodeCompilerService",
            "FlowSharpHopeService.HigherOrderProgrammingService, FlowSharpHopeService"
        };

        private static readonly string[][] LegacyNewtonsoftFsdFiles =
        {
            new[] { "Demos", "Hope", "FFDemo.fsd" },
            new[] { "Demos", "Hope", "FFDemo2.fsd" },
            new[] { "Demos", "Hope", "InsDemo.fsd" },
            new[] { "Demos", "Hope", "StandAlone.fsd" },
            new[] { "Article", "IoT", "WebSocketClientDemo.fsd" }
        };

        [TestMethod]
        public void ResolveMetadataReferences_BareNewtonsoftJson_UsesPackageOutputNotLegacyDll()
        {
            foreach (string compilerTypeName in CompilerTypeNames)
            {
                List<string> displays = ResolveMetadataReferenceDisplays(compilerTypeName, "Newtonsoft.Json.dll");
                string resolved = displays.FirstOrDefault(display =>
                    Path.GetFileName(display).Equals("Newtonsoft.Json.dll", StringComparison.OrdinalIgnoreCase));

                Assert.IsFalse(string.IsNullOrWhiteSpace(resolved), compilerTypeName);
                Assert.IsTrue(File.Exists(resolved), resolved);
                Assert.IsTrue(
                    resolved.IndexOf(Path.Combine("FlowSharpLib", "Lib", "Newtonsoft.Json.dll"), StringComparison.OrdinalIgnoreCase) < 0,
                    "Package output should not resolve through the legacy tracked DLL path.");
            }
        }

        [TestMethod]
        public void ResolveMetadataReferences_BareNewtonsoftJsonCasingMismatch_Resolves()
        {
            foreach (string compilerTypeName in CompilerTypeNames)
            {
                List<string> displays = ResolveMetadataReferenceDisplays(compilerTypeName, "newtonsoft.Json.dll");

                Assert.IsTrue(
                    displays.Any(display => Path.GetFileName(display).Equals("Newtonsoft.Json.dll", StringComparison.OrdinalIgnoreCase)),
                    compilerTypeName);
            }
        }

        [TestMethod]
        public void ResolveMetadataReferences_ExactAbsoluteAndRelativeFilePathsResolve()
        {
            string tempDir = CreateTempDirectory();
            string originalDirectory = Directory.GetCurrentDirectory();

            try
            {
                string tempAssemblyPath = Path.Combine(tempDir, "RelativeReference.dll");
                File.Copy(Assembly.GetExecutingAssembly().Location, tempAssemblyPath);

                foreach (string compilerTypeName in CompilerTypeNames)
                {
                    List<string> absoluteDisplays = ResolveMetadataReferenceDisplays(compilerTypeName, tempAssemblyPath);
                    AssertContainsResolvedPath(absoluteDisplays, tempAssemblyPath, compilerTypeName);

                    Directory.SetCurrentDirectory(tempDir);
                    List<string> relativeDisplays = ResolveMetadataReferenceDisplays(compilerTypeName, Path.GetFileName(tempAssemblyPath));
                    AssertContainsResolvedPath(relativeDisplays, tempAssemblyPath, compilerTypeName);
                }
            }
            finally
            {
                Directory.SetCurrentDirectory(originalDirectory);
                DeleteDirectoryWithRetries(tempDir);
            }
        }

        [TestMethod]
        public void ResolveMetadataReferences_TrustedPlatformAssemblyReferenceResolves()
        {
            foreach (string compilerTypeName in CompilerTypeNames)
            {
                List<string> displays = ResolveMetadataReferenceDisplays(compilerTypeName, "System.Runtime.dll");

                Assert.IsTrue(
                    displays.Any(display => Path.GetFileName(display).Equals("System.Runtime.dll", StringComparison.OrdinalIgnoreCase)),
                    compilerTypeName);
            }
        }

        [TestMethod]
        public void ResolveMetadataReferences_AppBaseOutputAssemblyReferenceResolves()
        {
            string testAssemblyFileName = Path.GetFileName(Assembly.GetExecutingAssembly().Location);
            string expectedPath = Path.Combine(AppContext.BaseDirectory, testAssemblyFileName);

            foreach (string compilerTypeName in CompilerTypeNames)
            {
                List<string> displays = ResolveMetadataReferenceDisplays(compilerTypeName, testAssemblyFileName);

                AssertContainsResolvedPath(displays, expectedPath, compilerTypeName);
            }
        }

        [TestMethod]
        public void ResolveMetadataReferences_LoadedAssemblyOutsideAppBaseResolves()
        {
            string tempDir = CreateTempDirectory();

            try
            {
                string assemblyPath = Path.Combine(tempDir, "LoadedReferenceDependency.dll");
                CompileSimpleAssembly(assemblyPath, "LoadedReferenceDependency");
                Assembly.LoadFrom(assemblyPath);

                foreach (string compilerTypeName in CompilerTypeNames)
                {
                    List<string> displays = ResolveMetadataReferenceDisplays(compilerTypeName, Path.GetFileName(assemblyPath));

                    AssertContainsResolvedPath(displays, assemblyPath, compilerTypeName);
                }
            }
            finally
            {
                DeleteDirectoryWithRetries(tempDir);
            }
        }

        [TestMethod]
        public void CompileWithRoslyn_BareNewtonsoftAssyRefCompilesForBothCompilerPaths()
        {
            foreach (string compilerTypeName in CompilerTypeNames)
            {
                CompileResult result = CompileSource(
                    compilerTypeName,
                    GetNewtonsoftSource(),
                    new List<string> { "Newtonsoft.Json.dll" });

                try
                {
                    Assert.IsFalse(result.Errors.Any(), compilerTypeName + ": " + string.Join(Environment.NewLine, result.Errors));
                    Assert.IsTrue(File.Exists(result.OutputPath), result.OutputPath);
                }
                finally
                {
                    DeleteDirectoryWithRetries(result.TempDirectory);
                }
            }
        }

        [TestMethod]
        public void CompileWithRoslyn_NewtonsoftAssyRefsFromLegacyFsdFilesCompileWithoutChangingFiles()
        {
            foreach (string fsdPath in GetLegacyNewtonsoftFsdFilePaths())
            {
                byte[] before = File.ReadAllBytes(fsdPath);
                List<string> refs = ExtractNewtonsoftAssyRefs(fsdPath);

                Assert.AreEqual(1, refs.Count, fsdPath);

                foreach (string compilerTypeName in CompilerTypeNames)
                {
                    CompileResult result = CompileSource(
                        compilerTypeName,
                        GetNewtonsoftSource(),
                        refs);

                    try
                    {
                        Assert.IsFalse(
                            result.Errors.Any(),
                            compilerTypeName + " " + fsdPath + ": " + string.Join(Environment.NewLine, result.Errors));
                        Assert.IsTrue(File.Exists(result.OutputPath), result.OutputPath);
                    }
                    finally
                    {
                        DeleteDirectoryWithRetries(result.TempDirectory);
                    }
                }

                byte[] after = File.ReadAllBytes(fsdPath);
                CollectionAssert.AreEqual(before, after, fsdPath);
            }
        }

        [TestMethod]
        public void CompileWithRoslyn_UnsupportedThirdPartyReferenceReportsClearDiagnostic()
        {
            foreach (string compilerTypeName in CompilerTypeNames)
            {
                CompileResult result = CompileSource(
                    compilerTypeName,
                    "namespace App { public class Demo { public int Value => 1; } }",
                    new List<string> { "Definitely.Missing.Package.dll" });

                try
                {
                    Assert.IsTrue(
                        result.Errors.Any(error => error.Contains("Assembly reference 'Definitely.Missing.Package.dll' could not be resolved.")),
                        compilerTypeName + ": " + string.Join(Environment.NewLine, result.Errors));
                }
                finally
                {
                    DeleteDirectoryWithRetries(result.TempDirectory);
                }
            }
        }

        private static List<string> ResolveMetadataReferenceDisplays(string compilerTypeName, string reference)
        {
            object compiler = CreateCompiler(compilerTypeName);
            MethodInfo method = compiler.GetType().GetMethod(
                "ResolveMetadataReferences",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(List<string>) },
                null);

            Assert.IsNotNull(method, compilerTypeName);

            var references = (IEnumerable)method.Invoke(compiler, new object[] { new List<string> { reference } });

            return references
                .Cast<object>()
                .Select(metadataReference => metadataReference.GetType().GetProperty("Display")?.GetValue(metadataReference) as string)
                .Where(display => !string.IsNullOrWhiteSpace(display))
                .Select(Path.GetFullPath)
                .ToList();
        }

        private static CompileResult CompileSource(string compilerTypeName, string source, List<string> refs)
        {
            string tempDir = CreateTempDirectory();
            string sourcePath = Path.Combine(tempDir, "LegacyAssyRefDemo.cs");
            string outputPath = Path.Combine(tempDir, "LegacyAssyRefDemo.dll");
            File.WriteAllText(sourcePath, source);

            object compiler = CreateCompiler(compilerTypeName);
            MethodInfo method = GetCompileMethod(compiler.GetType());
            Assert.IsNotNull(method, compilerTypeName);
            object compileResult = method.Invoke(
                compiler,
                new object[] { outputPath, new List<string> { sourcePath }, refs, false });

            return new CompileResult
            {
                TempDirectory = tempDir,
                OutputPath = outputPath,
                Errors = GetRoslynErrors(compileResult)
            };
        }

        private static List<string> GetLegacyNewtonsoftFsdFilePaths()
        {
            return LegacyNewtonsoftFsdFiles
                .Select(parts => FindRepoFile(parts))
                .ToList();
        }

        private static List<string> ExtractNewtonsoftAssyRefs(string fsdPath)
        {
            string text = File.ReadAllText(fsdPath);

            return Regex.Matches(
                    text,
                    "\"AssyRef\"\\s*:\\s*\"([^\"]*Newtonsoft\\.Json\\.dll)\"",
                    RegexOptions.IgnoreCase)
                .Cast<Match>()
                .Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string FindRepoFile(params string[] parts)
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (directory != null)
            {
                string path = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());

                if (File.Exists(path))
                {
                    return path;
                }

                directory = directory.Parent;
            }

            Assert.Fail("Could not find repo file: " + Path.Combine(parts));
            return null;
        }

        private static MethodInfo GetCompileMethod(Type compilerType)
        {
            if (compilerType.FullName == "FlowSharpCodeCompilerService.FlowSharpCodeCompilerService")
            {
                return compilerType.GetMethod(
                    "CompileWithRoslyn",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(string), typeof(List<string>), typeof(List<string>), typeof(bool) },
                    null);
            }

            return compilerType.GetMethod(
                "Compile",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(string), typeof(List<string>), typeof(List<string>), typeof(bool) },
                null);
        }

        private static object CreateCompiler(string compilerTypeName)
        {
            Type compilerType = Type.GetType(compilerTypeName, throwOnError: true);
            return Activator.CreateInstance(compilerType);
        }

        private static List<string> GetRoslynErrors(object compileResult)
        {
            var errorsText = new List<string>();
            object errorsObject = compileResult?.GetType().GetProperty("Errors")?.GetValue(compileResult);

            if (errorsObject is IEnumerable enumerable)
            {
                foreach (object error in enumerable)
                {
                    string errorText = error?.GetType().GetProperty("ErrorText")?.GetValue(error) as string;
                    errorsText.Add(errorText ?? "<no message>");
                }
            }

            return errorsText;
        }

        private static void CompileSimpleAssembly(string outputPath, string assemblyName)
        {
            var syntaxTree = CSharpSyntaxTree.ParseText(
                "namespace " + assemblyName + " { public class Marker { public string Value => \"ok\"; } }");
            var references = (((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")) ?? string.Empty)
                .Split(Path.PathSeparator)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => MetadataReference.CreateFromFile(path));
            var compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { syntaxTree },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var result = compilation.Emit(outputPath);

            if (!result.Success)
            {
                Assert.Fail(string.Join(Environment.NewLine, result.Diagnostics.Select(diagnostic => diagnostic.GetMessage())));
            }
        }

        private static string GetNewtonsoftSource()
        {
            return
                "using Newtonsoft.Json;\r\n" +
                "\r\n" +
                "namespace App\r\n" +
                "{\r\n" +
                "    public class Demo\r\n" +
                "    {\r\n" +
                "        public string Serialize()\r\n" +
                "        {\r\n" +
                "            return JsonConvert.SerializeObject(new { Name = \"FlowSharp\" });\r\n" +
                "        }\r\n" +
                "    }\r\n" +
                "}\r\n";
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), TempDirectoryPrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void AssertContainsResolvedPath(List<string> displays, string expectedPath, string context)
        {
            string expectedFullPath = Path.GetFullPath(expectedPath);

            Assert.IsTrue(
                displays.Any(display => string.Equals(display, expectedFullPath, StringComparison.OrdinalIgnoreCase)),
                context + " did not resolve " + expectedFullPath + Environment.NewLine + string.Join(Environment.NewLine, displays));
        }

        private static void DeleteDirectoryWithRetries(string path)
        {
            TestTempDirectory.AssertSafe(path, TempDirectoryPrefix);

            for (int i = 0; i < 5; i++)
            {
                try
                {
                    if (Directory.Exists(path))
                    {
                        Directory.Delete(path, true);
                    }

                    if (!Directory.Exists(path))
                    {
                        return;
                    }
                }
                catch
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Thread.Sleep(50);
                }
            }
        }

        private class CompileResult
        {
            public string TempDirectory { get; set; }
            public string OutputPath { get; set; }
            public List<string> Errors { get; set; }
        }
    }
}
