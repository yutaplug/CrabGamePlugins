using BepInEx;
using BepInEx.IL2CPP;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PluginManager
{
    // A plugin DLL. BepInEx only loads files ending in .dll, so a plugin is disabled by renaming
    // its file. Windows allows that while the DLL is loaded, but it only matters on the next start.
    internal sealed class PluginFile
    {
        const string DisabledSuffix = ".disabled";

        static List<PluginFile> all;

        readonly string path;
        readonly bool loaded;

        internal string Name { get; }
        internal bool Enabled { get; private set; }
        internal bool NeedsRestart => Enabled != loaded;

        // Read once, the first time the settings are opened. By then every plugin has been loaded.
        internal static List<PluginFile> All => all ??= Find();

        PluginFile(string path, string loadedName)
        {
            this.path = path;
            loaded = loadedName != null;
            Name = loadedName ?? Path.GetFileNameWithoutExtension(path);
            Enabled = File.Exists(path);
        }

        static List<PluginFile> Find()
        {
            string own = typeof(PluginFile).Assembly.GetName().Name + ".dll";

            // DLLs without a loaded plugin are left out, since those are libraries used by other plugins.
            var loaded = IL2CPPChainloader.Instance.Plugins.Values
                .GroupBy(p => Path.GetFullPath(p.Location), StringComparer.OrdinalIgnoreCase)
                .Select(g => new PluginFile(g.Key, g.First().Metadata.Name))
                .ToList();

            var disabled = Directory.GetFiles(Paths.PluginPath, "*.dll" + DisabledSuffix, SearchOption.AllDirectories)
                .Select(f => Path.GetFullPath(f.Substring(0, f.Length - DisabledSuffix.Length)))
                .Where(f => !File.Exists(f))
                .Select(f => new PluginFile(f, null));

            return loaded.Concat(disabled)
                .Where(p => !Path.GetFileName(p.path).Equals(own, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        internal void SetEnabled(bool enabled)
        {
            string from = enabled ? path + DisabledSuffix : path;
            string to = enabled ? path : path + DisabledSuffix;

            // A disabled copy can be left over if the plugin was reinstalled while it was disabled.
            if (!enabled && File.Exists(from))
                File.Delete(to);

            File.Move(from, to);
            Enabled = enabled;
        }
    }
}
