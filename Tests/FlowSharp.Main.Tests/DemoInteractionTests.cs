using System.Drawing;
using System.IO;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using FlowSharpLib;
using FlowSharpToolboxService;

namespace FlowSharp.Main.Tests
{
    [TestClass]
    public class DemoInteractionTests
    {
        [TestMethod]
        public void DemosReadme_DocumentsEveryDemoFile()
        {
            string demoRoot = FindRepoDirectory("Demos");
            string readmePath = Path.Combine(demoRoot, "README.md");
            string readme = File.ReadAllText(readmePath);
            string[] demoFiles = Directory
                .GetFiles(demoRoot, "*.fsd", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(demoRoot, path).Replace(Path.DirectorySeparatorChar, '\\'))
                .OrderBy(path => path)
                .ToArray();

            foreach (string demoFile in demoFiles)
            {
                StringAssert.Contains(readme, demoFile, demoFile);
            }
        }

        [TestMethod]
        [DataRow(@"btntest.fsd")]
        [DataRow(@"Hello FlowSharpCode.fsd")]
        [DataRow(@"http vs websocket.fsd")]
        [DataRow(@"HuntTheWumpus.fsd")]
        [DataRow(@"soundPlayer.fsd")]
        [DataRow(@"websockettest.fsd")]
        [DataRow(@"winctrl-test.fsd")]
        [DataRow(@"Python\HelloWorld.fsd")]
        [DataRow(@"Hope\FFDemo.fsd")]
        [DataRow(@"Hope\FFDemo2.fsd")]
        [DataRow(@"Hope\HelloWorld.fsd")]
        [DataRow(@"Hope\InsDemo.fsd")]
        [DataRow(@"Hope\StandAlone.fsd")]
        public void DemoFile_DeserializesAndContainsElements(string relativeDemoPath)
        {
            _ = new PluginManager();
            BaseController controller = CreateController();
            string demoPath = FindRepoFile(new[] { "Demos" }.Concat(relativeDemoPath.Split('\\')).ToArray());
            string data = File.ReadAllText(demoPath);

            var elements = Persist.Deserialize(controller.Canvas, data);
            controller.AddElements(elements);

            Assert.IsTrue(controller.Elements.Count > 0, relativeDemoPath);
        }

        [TestMethod]
        public void HelloFlowSharpCodeDemo_AllowsAddedEllipseMoveAndResize()
        {
            BaseController controller = CreateController();
            string demoPath = FindRepoFile("Demos", "Hello FlowSharpCode.fsd");
            string data = File.ReadAllText(demoPath);
            var elements = Persist.Deserialize(controller.Canvas, data);
            controller.AddElements(elements);

            var ellipse = new Ellipse(controller.Canvas)
            {
                DisplayRectangle = new Rectangle(380, 45, 60, 60)
            };
            ellipse.UpdateZoomRectangle();
            controller.AddElement(ellipse);

            controller.SelectElement(ellipse);
            controller.MoveSelectedElements(new Point(10, 5));
            ellipse.UpdateSize(ellipse.GetBottomRightAnchor(), new Point(12, 8));

            Assert.AreEqual(new Rectangle(390, 50, 72, 68), ellipse.DisplayRectangle);
            Assert.AreEqual(2, controller.Elements.Count);
            Assert.IsTrue(controller.Elements.OfType<Box>().Any(el => el.Text == "Hello FlowSharpCode!"));
        }

        [TestMethod]
        [DataRow("http vs websocket.fsd")]
        [DataRow("HuntTheWumpus.fsd")]
        [DataRow("soundPlayer.fsd")]
        public void LegacyHigherOrderProgrammingDemos_LoadWithHopeReceptorShapes(string demoFileName)
        {
            _ = new PluginManager();
            BaseController controller = CreateController();
            string demoPath = FindRepoFile("Demos", demoFileName);
            string data = File.ReadAllText(demoPath);

            var elements = Persist.Deserialize(controller.Canvas, data);
            controller.AddElements(elements);

            Assert.IsTrue(controller.Elements.Count > 0);
            Assert.IsTrue(controller.Elements.Any(el => el.GetType().FullName == "HopeShapes.AgentReceptorShape"));
        }

        [TestMethod]
        public void HuntTheWumpusDemo_LoadsWithinVisibleCanvasOrigin()
        {
            _ = new PluginManager();
            BaseController controller = CreateController();
            string demoPath = FindRepoFile("Demos", "HuntTheWumpus.fsd");
            string data = File.ReadAllText(demoPath);

            var elements = Persist.Deserialize(controller.Canvas, data);

            Assert.IsTrue(elements.Min(el => el.DisplayRectangle.Left) >= 0);
            Assert.IsTrue(elements.Min(el => el.DisplayRectangle.Top) >= 0);
        }

        private static BaseController CreateController()
        {
            var canvas = new Canvas();
            canvas.CreateBitmap(640, 360);
            return new CanvasController(canvas);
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

        private static string FindRepoDirectory(params string[] parts)
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (directory != null)
            {
                string path = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());

                if (Directory.Exists(path))
                {
                    return path;
                }

                directory = directory.Parent;
            }

            Assert.Fail("Could not find repo directory: " + Path.Combine(parts));
            return null;
        }
    }
}
