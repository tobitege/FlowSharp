using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using Clifton.Core.ExtensionMethods;

using FlowSharpLib;
using FlowSharpServiceInterfaces;

namespace FlowSharpToolboxService
{
    public class PluginManager
    {
        private const string LegacyHigherOrderProgrammingShapesAssemblyName = "HigherOrderProgrammingShapes";
        private const string LegacyPluginExampleAssemblyName = "PluginExample";
        private const string LegacyReceptorTypeName = "FlowSharpCodeShapes.Receptor";
        private const string LegacyButtonShapeTypeName = "PluginExample.ButtonShape";
        private const string LegacyCheckboxShapeTypeName = "PluginExample.CheckboxShape";
        private const string HopeShapesAssemblyName = "HopeShapes";
        private const string AgentReceptorShapeTypeName = "HopeShapes.AgentReceptorShape";
        private const string FlowSharpWindowsControlShapesAssemblyName = "FlowSharpWindowsControlShapes";
        private const string ButtonShapeTypeName = "FlowSharpWindowsControlShapes.ButtonShape";
        private const string CheckboxShapeTypeName = "FlowSharpWindowsControlShapes.CheckboxShape";

        protected List<Type> pluginShapes = new List<Type>();
        protected List<Assembly> pluginAssemblies = new List<Assembly>();
        protected List<string> pluginFiles = new List<string>();

        public PluginManager()
        {
            Persist.AssemblyResolver = AssemblyResolver;
            Persist.TypeResolver = TypeResolver;
        }

        public void InitializePlugins()
        {
            string pluginFileListPath = ResolvePluginFileListPath();

            if (File.Exists(pluginFileListPath))
            {
                string[] plugins = File.ReadAllLines(pluginFileListPath);

                foreach (string plugin in plugins.Where(p => !String.IsNullOrWhiteSpace(p) && !p.BeginsWith("#")))
                {
                    RegisterPlugin(ResolvePluginAssemblyPath(pluginFileListPath, plugin));
                }
            }
        }

        public void UpdatePlugins()
        {
            string pluginFileListPath = ResolvePluginFileListPath();

            if (File.Exists(pluginFileListPath))
            {
                string[] plugins = File.ReadAllLines(pluginFileListPath);

                foreach (string plugin in plugins.Where(p => !String.IsNullOrWhiteSpace(p) && !p.BeginsWith("#")))
                {
                    string resolvedPluginPath = ResolvePluginAssemblyPath(pluginFileListPath, plugin);

                    if (!pluginFiles.Contains(resolvedPluginPath))
                    {
                        RegisterPlugin(resolvedPluginPath);
                    }
                }
            }
        }

        public List<Type> GetShapeTypes()
        {
            return pluginShapes;
        }

        protected void RegisterPlugin(string plugin)
        {
            if (pluginFiles.Contains(plugin, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                Assembly assy = Assembly.LoadFrom(plugin);
                pluginAssemblies.Add(assy);

                assy.GetTypes().ForEach(t =>
                {
                    if (t.IsSubclassOf(typeof(GraphicElement)))
                    {
                        pluginShapes.Add(t);
                    }
                });

                pluginFiles.Add(plugin);
            }
            catch (Exception ex)
            {
                MessageBox.Show(plugin + "\r\n" + ex.Message, "Plugin Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected virtual string ResolvePluginFileListPath()
        {
            if (File.Exists(Constants.PLUGIN_FILE_LIST))
            {
                return Path.GetFullPath(Constants.PLUGIN_FILE_LIST);
            }

            string appBasePath = AppContext.BaseDirectory;
            return Path.Combine(appBasePath, Constants.PLUGIN_FILE_LIST);
        }

        protected virtual string ResolvePluginAssemblyPath(string pluginFileListPath, string pluginAssemblyPath)
        {
            if (Path.IsPathRooted(pluginAssemblyPath))
            {
                return pluginAssemblyPath;
            }

            if (File.Exists(pluginAssemblyPath))
            {
                return Path.GetFullPath(pluginAssemblyPath);
            }

            string pluginListDirectory = Path.GetDirectoryName(pluginFileListPath);

            if (String.IsNullOrWhiteSpace(pluginListDirectory))
            {
                pluginListDirectory = AppContext.BaseDirectory;
            }

            string pluginPathFromListDirectory = Path.Combine(pluginListDirectory, pluginAssemblyPath);

            if (File.Exists(pluginPathFromListDirectory))
            {
                return pluginPathFromListDirectory;
            }

            string appBasePluginPath = Path.Combine(AppContext.BaseDirectory, pluginAssemblyPath);
            return appBasePluginPath;
        }

        protected Assembly AssemblyResolver(AssemblyName assyName)
        {
            Assembly ret = null;

            if (assyName.Name == LegacyHigherOrderProgrammingShapesAssemblyName)
            {
                ret = ResolveAssembly(HopeShapesAssemblyName);
            }

            foreach (Assembly assy in pluginAssemblies)
            {
                if (ret == null && assy.FullName == assyName.FullName)
                {
                    ret = assy;
                    break;
                }
            }

            if (ret == null)
            {
                ret = ResolveAssembly(assyName.FullName);
            }

            return ret;
        }

        protected Type TypeResolver(Assembly assy, string typeName, bool ignoreCase)
        {
            if (assy.GetName().Name == HopeShapesAssemblyName && typeName == LegacyReceptorTypeName)
            {
                return assy.GetType(AgentReceptorShapeTypeName, throwOnError: false, ignoreCase: ignoreCase);
            }

            if (assy.GetName().Name == LegacyPluginExampleAssemblyName)
            {
                if (typeName == LegacyButtonShapeTypeName)
                {
                    return ResolveAssembly(FlowSharpWindowsControlShapesAssemblyName)
                        .GetType(ButtonShapeTypeName, throwOnError: false, ignoreCase: ignoreCase);
                }

                if (typeName == LegacyCheckboxShapeTypeName)
                {
                    return ResolveAssembly(FlowSharpWindowsControlShapesAssemblyName)
                        .GetType(CheckboxShapeTypeName, throwOnError: false, ignoreCase: ignoreCase);
                }
            }

            return assy.GetType(typeName, throwOnError: false, ignoreCase: ignoreCase);
        }

        private Assembly ResolveAssembly(string assemblyName)
        {
            Assembly ret = pluginAssemblies.FirstOrDefault(assy => assy.GetName().Name == assemblyName || assy.FullName == assemblyName);

            if (ret != null)
            {
                return ret;
            }

            return Assembly.Load(assemblyName);
        }
    }
}
