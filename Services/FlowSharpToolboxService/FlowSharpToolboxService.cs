/*
* Copyright (c) Marc Clifton
* The Code Project Open License (CPOL) 1.02
* http://www.codeproject.com/info/cpol10.aspx
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using Clifton.Core.ExtensionMethods;
using Clifton.Core.ModuleManagement;
using Clifton.Core.Semantics;
using Clifton.Core.ServiceManagement;

using FlowSharpLib;
using FlowSharpServiceInterfaces;

namespace FlowSharpToolboxService
{
    public class FlowSharpCanvasModule : IModule
    {
        public void InitializeServices(IServiceManager serviceManager)
        {
            serviceManager.RegisterSingleton<IFlowSharpToolboxService, FlowSharpToolboxService>();
        }
    }

    public class FlowSharpToolboxService : ServiceBase, IFlowSharpToolboxService
    {
        public BaseController Controller => toolboxController;
        public List<Type> ShapeList => allShapes;

        protected ToolboxCanvas toolboxCanvas;
        protected ToolboxController toolboxController;
        protected Control pnlToolbox;
        protected List<Type> allShapes = new List<Type>();
        protected PluginManager pluginManager = new PluginManager();

        public override void Initialize(IServiceManager svcMgr)
        {
            base.Initialize(svcMgr);
            ServiceManager.Get<ISemanticProcessor>().Register<FlowSharpMembrane, FlowSharpToolboxReceptor>();
        }

        public override void FinishedInitialization()
        {
            base.FinishedInitialization();
        }

        public void CreateToolbox(Control parent)
        {
            pnlToolbox = parent;
            toolboxCanvas = new ToolboxCanvas();
            toolboxController = new ToolboxController(ServiceManager, toolboxCanvas);
            toolboxCanvas.Controller = toolboxController;
            toolboxCanvas.Initialize(parent);
            allShapes.Clear();
        }

        public void ResetDisplacement()
        {
            toolboxController.ResetDisplacement();
        }

        public void InitializeToolbox()
        {
            // Initialize built-in shapes.
            // TODO: FlowSharpLib.dll can be a dll listed in the plugin list.
            var sTmp = Path.GetDirectoryName(Application.ExecutablePath); // normalize path separators!
            //string fslPath = Path.Combine(Application.ExecutablePath.LeftOfRightmostOf("\\"), "FlowSharpLib.dll");
            string fslPath = Path.Combine(sTmp, "FlowSharpLib.dll");
            Assembly assy = Assembly.LoadFrom(fslPath);
            IEnumerable<Type> shapes = assy.GetTypes().Where(t => t.IsSubclassOf(typeof(GraphicElement)) && !t.IsAbstract);
            AddShapes(shapes);
        }

        public void InitializePluginsInToolbox()
        {
            pluginManager.InitializePlugins();
            IEnumerable<Type> pluginShapes = pluginManager.GetShapeTypes().Where(t => !t.IsAbstract);
            AddShapes(pluginShapes);
        }

        public void UpdateToolboxPaths()
        {
            toolboxController.Elements.ForEach(el => el.UpdatePath());
        }

        protected void AddShapes(IEnumerable<Type> shapes)
        {
            var newShapes = shapes.Where(t => !ContainsShapeType(t)).ToList();
            allShapes.AddRange(newShapes);

            var orderedShapes = (from t in newShapes
                                 select new
                                 {
                                     ShapeType = t,
                                     Order = t.GetCustomAttribute(typeof(ToolboxOrderAttribute)) == null ? 9999 : ((ToolboxOrderAttribute)t.GetCustomAttribute(typeof(ToolboxOrderAttribute))).Order,
                                 }).OrderBy(q => q.Order);


            orderedShapes.ForEach(t =>
            {
                // Show only shapes that are not excluded from the toolbox (which should use a GraphicElement with ToolboxShape metadata.
                if (t.ShapeType.GetCustomAttribute(typeof(ExcludeFromToolboxAttribute)) == null)
                {
                    GraphicElement el = Activator.CreateInstance(t.ShapeType, new object[] { toolboxCanvas }) as GraphicElement;
                    el.DisplayRectangle = el.ToolboxDisplayRectangle;
                    toolboxController.AddElement(el);
                }
            });
        }

        private bool ContainsShapeType(Type shapeType)
        {
            return allShapes.Any(t =>
                t.FullName == shapeType.FullName &&
                t.Assembly.GetName().Name == shapeType.Assembly.GetName().Name);
        }
    }

    public class FlowSharpToolboxReceptor : IReceptor
    {
    }
}
