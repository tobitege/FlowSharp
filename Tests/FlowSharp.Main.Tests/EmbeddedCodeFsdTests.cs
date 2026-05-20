using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;

using FlowSharpCodeShapeInterfaces;
using FlowSharpLib;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FlowSharp.Main.Tests
{
    [TestClass]
    public class EmbeddedCodeFsdTests
    {
        private const string TempDirectoryPrefix = "flowsharp-embedded-code-fsd-";

        [TestMethod]
        [DataRow(
            "FlowSharpCode",
            @"Tests\FlowSharp.Main.Tests\Fixtures\EmbeddedCode\FlowSharpCode\csharp-newtonsoft.fsd",
            "FlowSharpCodeCompilerService.FlowSharpCodeCompilerService, FlowSharpCodeCompilerService",
            "App.FlowSharpCodeFixture",
            "FlowSharpCode",
            42)]
        [DataRow(
            "HOPE",
            @"Tests\FlowSharp.Main.Tests\Fixtures\EmbeddedCode\HOPE\hope-receptor-newtonsoft.fsd",
            "FlowSharpHopeService.HigherOrderProgrammingService, FlowSharpHopeService",
            "App.HopeFixture",
            "HOPE",
            7)]
        public void EmbeddedCodeFsd_CompilesAndRunsEmbeddedCSharp(
            string category,
            string relativePath,
            string compilerTypeName,
            string typeName,
            string expectedKind,
            int expectedValue)
        {
            string root = FindRepoRoot();
            string fsdPath = Path.Combine(root, relativePath);
            var canvas = new Canvas();
            canvas.CreateBitmap(640, 360);

            List<GraphicElement> elements = Persist.Deserialize(canvas, File.ReadAllText(fsdPath));
            List<string> codeBlocks = elements
                .Where(element => element.Json.TryGetValue("Code", out var code) && !string.IsNullOrWhiteSpace(code))
                .Select(element => element.Json["Code"])
                .ToList();
            List<string> references = elements
                .OfType<IAssemblyReferenceBox>()
                .Select(reference => reference.Filename)
                .Where(reference => !string.IsNullOrWhiteSpace(reference))
                .ToList();

            Assert.AreEqual(1, codeBlocks.Count, category + " fixture should contain one embedded C# code block.");
            CollectionAssert.Contains(references, "Newtonsoft.Json.dll", category + " fixture should exercise legacy bare Newtonsoft resolution.");

            string tempDir = CreateTempDirectory();

            try
            {
                CompileResult compileResult = CompileEmbeddedCode(compilerTypeName, tempDir, codeBlocks, references);
                Assert.IsFalse(
                    compileResult.Errors.Any(),
                    category + ": " + string.Join(Environment.NewLine, compileResult.Errors));

                string jsonResult = InvokeRunMethod(compileResult.OutputPath, typeName);
                using JsonDocument document = JsonDocument.Parse(jsonResult);

                Assert.AreEqual(expectedKind, document.RootElement.GetProperty("Kind").GetString(), category);
                Assert.AreEqual(expectedValue, document.RootElement.GetProperty("Value").GetInt32(), category);
            }
            finally
            {
                DeleteDirectoryWithRetries(tempDir);
            }
        }

        private static CompileResult CompileEmbeddedCode(
            string compilerTypeName,
            string tempDir,
            List<string> codeBlocks,
            List<string> references)
        {
            var sourcePaths = new List<string>();

            for (int i = 0; i < codeBlocks.Count; i++)
            {
                string sourcePath = Path.Combine(tempDir, "EmbeddedCode" + i + ".cs");
                File.WriteAllText(sourcePath, codeBlocks[i]);
                sourcePaths.Add(sourcePath);
            }

            string outputPath = Path.Combine(tempDir, "EmbeddedCodeFixture.dll");
            object compiler = CreateCompiler(compilerTypeName);
            MethodInfo method = GetCompileMethod(compiler.GetType());
            Assert.IsNotNull(method, compilerTypeName);
            object compileResult = method.Invoke(
                compiler,
                new object[] { outputPath, sourcePaths, references, false });

            return new CompileResult
            {
                OutputPath = outputPath,
                Errors = GetRoslynErrors(compileResult)
            };
        }

        private static string InvokeRunMethod(string assemblyPath, string typeName)
        {
            byte[] assemblyBytes = File.ReadAllBytes(assemblyPath);
            byte[] pdbBytes = File.ReadAllBytes(Path.ChangeExtension(assemblyPath, ".pdb"));
            Assembly assembly = Assembly.Load(assemblyBytes, pdbBytes);
            Type type = assembly.GetType(typeName, throwOnError: true);
            MethodInfo method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);

            Assert.IsNotNull(method, typeName + ".Run");
            return (string)method.Invoke(null, Array.Empty<object>());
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

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), TempDirectoryPrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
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

        private static string FindRepoRoot()
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (directory != null)
            {
                string solutionPath = Path.Combine(directory.FullName, "FlowSharp.sln");

                if (File.Exists(solutionPath))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            Assert.Fail("Could not find FlowSharp repository root.");
            return null;
        }

        private class CompileResult
        {
            public string OutputPath { get; set; }
            public List<string> Errors { get; set; }
        }
    }
}
