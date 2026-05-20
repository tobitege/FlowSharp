using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;

using Clifton.Core.ServiceManagement;
using Clifton.DockingFormService;
using Clifton.WinForm.ServiceInterfaces;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using FlowSharpCodeService;
using FlowSharpCodeServiceInterfaces;
using FlowSharpLib;

namespace FlowSharp.Main.Tests
{
    [TestClass]
    public class PanelRestoreTests
    {
        [TestMethod]
        public void DefaultLayout_RestoresToolboxAndPropertyGridPanels()
        {
            string layoutPath = FindRepoFile("defaultLayout.xml");
            XDocument layout = XDocument.Load(layoutPath);
            List<string> persistStrings = layout
                .Descendants("Content")
                .Select(content => (string)content.Attribute("PersistString"))
                .Where(value => !string.IsNullOrEmpty(value))
                .ToList();

            CollectionAssert.Contains(persistStrings, "Clifton.DockingFormService.GenericDockContent,Canvas");
            CollectionAssert.Contains(persistStrings, "Clifton.DockingFormService.GenericDockContent,Toolbox");
            CollectionAssert.Contains(persistStrings, "Clifton.DockingFormService.GenericDockContent,PropertyGrid");
        }

        [TestMethod]
        public void CodeService_WhenNoEditorPanelWasRestored_CreatesCSharpEditorPanel()
        {
            var canvasDocument = new GenericDockContent(FlowSharpServiceInterfaces.Constants.META_CANVAS);
            var dockingService = new TestDockingFormService();
            dockingService.Documents.Add(canvasDocument);
            var editorService = new TestCodeEditorService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IDockingFormService>(dockingService);
            serviceManager.RegisterSingleton<IFlowSharpCodeEditorService>(editorService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);

            codeService.InvokeOnFlowSharpInitialized();

            Assert.AreSame(canvasDocument, dockingService.LastRelativePane);
            Assert.AreEqual(DockAlignment.Bottom, dockingService.LastDockAlignment);
            Assert.AreEqual(FlowSharpCodeServiceInterfaces.Constants.META_CSHARP_EDITOR, dockingService.LastCreatedMetadata);
            Assert.IsNotNull(editorService.LastEditorParent);
            Assert.AreEqual("Clifton.Core.dll", editorService.LastAssembly);
        }

        [TestMethod]
        public void CodeService_WhenOnlyNonCSharpEditorPanelWasRestored_CreatesCSharpEditorPanel()
        {
            var scintillaDocument = new GenericDockContent(FlowSharpCodeServiceInterfaces.Constants.META_SCINTILLA_EDITOR);
            var dockingService = new TestDockingFormService();
            dockingService.Documents.Add(scintillaDocument);
            var editorService = new TestCodeEditorService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IDockingFormService>(dockingService);
            serviceManager.RegisterSingleton<IFlowSharpCodeEditorService>(editorService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);

            codeService.InvokeOnFlowSharpInitialized();

            Assert.AreEqual(FlowSharpCodeServiceInterfaces.Constants.META_CSHARP_EDITOR, dockingService.LastCreatedMetadata);
            Assert.IsNotNull(editorService.LastEditorParent);
            Assert.AreEqual("Clifton.Core.dll", editorService.LastAssembly);
        }

        [TestMethod]
        public void CodeService_WhenCSharpEditorPanelIsRestored_SetsTitleAndCreatesEditor()
        {
            var editorDocument = new GenericDockContent(FlowSharpCodeServiceInterfaces.Constants.META_CSHARP_EDITOR);
            var editorService = new TestCodeEditorService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IFlowSharpCodeEditorService>(editorService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);

            codeService.InvokeOnContentResolver(editorDocument, FlowSharpCodeServiceInterfaces.Constants.META_CSHARP_EDITOR);

            Assert.AreEqual("C# Editor", editorDocument.Text);
            Assert.AreEqual(1, editorDocument.Controls.Count);
            Assert.AreEqual(FlowSharpCodeServiceInterfaces.Constants.META_CSHARP_EDITOR, editorDocument.Controls[0].Tag);
            Assert.AreSame(editorDocument.Controls[0], editorService.LastEditorParent);
            Assert.AreEqual("Clifton.Core.dll", editorService.LastAssembly);
        }

        [TestMethod]
        public void CodeService_WhenOutputPanelIsRestored_SetsTitleAndCreatesOutputWindow()
        {
            var outputDocument = new GenericDockContent(FlowSharpCodeServiceInterfaces.Constants.META_OUTPUT);
            var outputService = new TestOutputWindowService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IFlowSharpCodeOutputWindowService>(outputService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);

            codeService.InvokeOnContentResolver(outputDocument, FlowSharpCodeServiceInterfaces.Constants.META_OUTPUT);

            Assert.AreEqual("Output", outputDocument.Text);
            Assert.AreEqual(1, outputDocument.Controls.Count);
            Assert.AreEqual(FlowSharpCodeServiceInterfaces.Constants.META_OUTPUT, outputDocument.Controls[0].Tag);
            Assert.AreSame(outputDocument.Controls[0], outputService.LastOutputParent);
        }

        [TestMethod]
        public void CodeService_WhenCodeElementIsSelected_PushesCodeIntoEditors()
        {
            var csharpEditorService = new TestCodeEditorService();
            var scintillaEditorService = new TestScintillaEditorService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IFlowSharpCodeEditorService>(csharpEditorService);
            serviceManager.RegisterSingleton<IFlowSharpScintillaEditorService>(scintillaEditorService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);
            var canvas = new Canvas();
            canvas.CreateBitmap(640, 360);
            var element = new Box(canvas);
            element.Json["Code"] = "public class Demo { }";
            element.Json["python"] = "print('demo')";

            codeService.InvokeOnElementSelected(element);

            Assert.AreEqual("C#", csharpEditorService.LastSetTextLanguage);
            Assert.AreEqual("public class Demo { }", csharpEditorService.LastSetText);
            Assert.AreEqual(element.Id.ToString(), csharpEditorService.Filename);
            Assert.AreEqual(0, csharpEditorService.LastPosition);
            Assert.AreEqual("python", scintillaEditorService.LastSetTextLanguage);
            Assert.AreEqual("print('demo')", scintillaEditorService.LastSetText);
        }

        [TestMethod]
        public void CodeService_WhenHelloFlowSharpCodeShapeIsSelected_PushesEmbeddedCodeIntoCSharpEditor()
        {
            var csharpEditorService = new TestCodeEditorService();
            var scintillaEditorService = new TestScintillaEditorService();
            var serviceManager = new ServiceManager();
            serviceManager.RegisterSingleton<IFlowSharpCodeEditorService>(csharpEditorService);
            serviceManager.RegisterSingleton<IFlowSharpScintillaEditorService>(scintillaEditorService);
            var codeService = new TestableFlowSharpCodeService();
            codeService.Initialize(serviceManager);
            var canvas = new Canvas();
            canvas.CreateBitmap(640, 360);
            string demoPath = FindRepoFile("Demos", "Hello FlowSharpCode.fsd");
            string data = File.ReadAllText(demoPath);
            GraphicElement element = Persist.Deserialize(canvas, data).Single(el => el.Text == "Hello FlowSharpCode!");

            codeService.InvokeOnElementSelected(element);

            Assert.AreEqual("C#", csharpEditorService.LastSetTextLanguage);
            StringAssert.Contains(csharpEditorService.LastSetText, "Console.WriteLine(\"Hello FlowSharpCode!\");");
            Assert.AreEqual(element.Id.ToString(), csharpEditorService.Filename);
        }

        private static string FindRepoFile(string filename)
        {
            string directory = Directory.GetCurrentDirectory();

            while (!string.IsNullOrEmpty(directory))
            {
                string candidate = Path.Combine(directory, filename);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = Directory.GetParent(directory)?.FullName;
            }

            throw new FileNotFoundException(filename);
        }

        private static string FindRepoFile(params string[] pathParts)
        {
            string directory = Directory.GetCurrentDirectory();

            while (!string.IsNullOrEmpty(directory))
            {
                string candidate = Path.Combine(new[] { directory }.Concat(pathParts).ToArray());
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = Directory.GetParent(directory)?.FullName;
            }

            throw new FileNotFoundException(Path.Combine(pathParts));
        }

        private sealed class TestableFlowSharpCodeService : FlowSharpCodeService.FlowSharpCodeService
        {
            public void InvokeOnFlowSharpInitialized()
            {
                OnFlowSharpInitialized(this, EventArgs.Empty);
            }

            public void InvokeOnContentResolver(Control dockContent, string metadata)
            {
                OnContentResolver(this, new ContentLoadedEventArgs
                {
                    DockContent = dockContent,
                    Metadata = metadata
                });
            }

            public void InvokeOnElementSelected(GraphicElement element)
            {
                OnElementSelected(this, new ElementEventArgs
                {
                    Element = element
                });
            }
        }

        private sealed class TestDockingFormService : ServiceBase, IDockingFormService
        {
            public event EventHandler<ContentLoadedEventArgs> ContentLoaded
            {
                add { }
                remove { }
            }

            public event EventHandler<EventArgs> ActiveDocumentChanged
            {
                add { }
                remove { }
            }

            public event EventHandler<DockDocumentClosingEventArgs> DocumentClosing
            {
                add { }
                remove { }
            }

            public Panel DockPanel { get; } = new Panel();
            public List<IDockDocument> Documents { get; } = new List<IDockDocument>();
            public Control LastRelativePane { get; private set; }
            public DockAlignment LastDockAlignment { get; private set; }
            public string LastCreatedMetadata { get; private set; }

            public Form CreateMainForm<T>() where T : Form, new()
            {
                throw new NotSupportedException();
            }

            public Control CreateDocument(DockState dockState, string tabText, string metadata = "")
            {
                return CreateDocument(metadata);
            }

            public Control CreateDocument(Control pane, DockAlignment dockAlignment, string tabText, string metadata = "", double portion = 0.25)
            {
                LastRelativePane = pane;
                LastDockAlignment = dockAlignment;
                return CreateDocument(metadata);
            }

            public Control CreateDocument(Control panel, DockState dockState, string tabText, string metadata = "")
            {
                return CreateDocument(metadata);
            }

            public void SetActiveDocument(IDockDocument document)
            {
                throw new NotSupportedException();
            }

            public void LoadLayout(string filename)
            {
                throw new NotSupportedException();
            }

            public void SaveLayout(string filename)
            {
                throw new NotSupportedException();
            }

            private Control CreateDocument(string metadata)
            {
                var document = new GenericDockContent(metadata);
                Documents.Add(document);
                LastCreatedMetadata = metadata;
                return document;
            }
        }

        private sealed class TestCodeEditorService : ServiceBase, IFlowSharpCodeEditorService
        {
            public event EventHandler<TextChangedEventArgs> TextChanged
            {
                add { }
                remove { }
            }

            public string Filename { get; set; }
            public Control LastEditorParent { get; private set; }
            public string LastAssembly { get; private set; }
            public string LastSetTextLanguage { get; private set; }
            public string LastSetText { get; private set; }
            public int LastPosition { get; private set; } = -1;

            public void CreateEditor(Control parent)
            {
                LastEditorParent = parent;
            }

            public void AddAssembly(string filename)
            {
                LastAssembly = filename;
            }

            public void AddAssembly(Type t) { throw new NotSupportedException(); }
            public int GetPosition() { return LastPosition; }
            public void SetPosition(int pos) { LastPosition = pos; }
            public void SetText(string language, string text)
            {
                LastSetTextLanguage = language;
                LastSetText = text;
            }
        }

        private sealed class TestScintillaEditorService : ServiceBase, IFlowSharpScintillaEditorService
        {
            public event EventHandler<TextChangedEventArgs> TextChanged
            {
                add { }
                remove { }
            }

            public Control LastEditorParent { get; private set; }
            public string LastEditorLanguage { get; private set; }
            public string LastSetTextLanguage { get; private set; }
            public string LastSetText { get; private set; }

            public void CreateEditor(Control parent, string language)
            {
                LastEditorParent = parent;
                LastEditorLanguage = language;
            }

            public void SetText(string language, string text)
            {
                LastSetTextLanguage = language;
                LastSetText = text;
            }
        }

        private sealed class TestOutputWindowService : ServiceBase, IFlowSharpCodeOutputWindowService
        {
            public Control LastOutputParent { get; private set; }

            public void CreateOutputWindow()
            {
                throw new NotSupportedException();
            }

            public void CreateOutputWindow(Control parent)
            {
                LastOutputParent = parent;
            }

            public void Write(string text) { throw new NotSupportedException(); }
            public void WriteLine(string line) { throw new NotSupportedException(); }
            public void Clear() { throw new NotSupportedException(); }
        }
    }
}
