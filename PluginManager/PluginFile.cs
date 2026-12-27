using BepInEx;
using BepInEx.IL2CPP;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PluginManager
{
    // A plugin DLL. BepInEx only loads files ending in .dll, so a plugin is disabled by renaming
    // its file. Windows allows that while the DLL is loaded, but it only matters on the next start.
    internal sealed class PluginFile
    {
        const string DisabledSuffix = ".disabled";
        const string DownloadSuffix = ".download";
        const string ReplacedSuffix = ".replaced";

        static List<PluginFile> all;

        readonly string path;
        readonly string guid;

        internal string Name { get; }
        internal string Version { get; private set; }
        internal bool Enabled { get; private set; }
        internal bool Updated { get; private set; }

        // The newest version on GitHub, or null if it is not known or the plugin is not from there.
        internal string Latest { get; set; }

        internal bool Loaded => guid != null;
        internal bool NeedsRestart => Enabled != Loaded || Updated;
        internal bool HasUpdate => Latest != null && Parse(Latest) > Parse(Version);

        // PluginManager itself. It is updated like the others, but could not be turned on again in game.
        internal bool IsSelf => guid == Plugin.GUID;

        // The name on GitHub. Every plugin there has the same name for its DLL and its GUID, so a
        // plugin by someone else is not replaced because its DLL happens to have the same name.
        // Disabled plugins are not loaded, so their GUID is not known until they are enabled again.
        internal string DownloadName => Path.GetFileNameWithoutExtension(path) == guid ? guid : null;

        // Read once, after every plugin has been loaded.
        internal static List<PluginFile> All => all ??= Find();

        string CurrentPath => Enabled ? path : path + DisabledSuffix;

        PluginFile(string path, BepInPlugin loaded)
        {
            this.path = path;
            guid = loaded?.GUID;
            Enabled = File.Exists(path);
            Name = loaded?.Name ?? Path.GetFileNameWithoutExtension(path);
            Version = loaded?.Version?.ToString() ?? AssemblyName.GetAssemblyName(CurrentPath).Version.ToString(3);
        }

        static List<PluginFile> Find()
        {
            // DLLs without a loaded plugin are left out, since those are libraries used by other plugins.
            var loaded = IL2CPPChainloader.Instance.Plugins.Values
                .GroupBy(p => Path.GetFullPath(p.Location), StringComparer.OrdinalIgnoreCase)
                .Select(g => new PluginFile(g.Key, g.First().Metadata))
                .ToList();

            var disabled = Directory.GetFiles(Paths.PluginPath, "*.dll" + DisabledSuffix, SearchOption.AllDirectories)
                .Select(f => Path.GetFullPath(f.Substring(0, f.Length - DisabledSuffix.Length)))
                .Where(f => !File.Exists(f))
                .Select(f => new PluginFile(f, null));

            return loaded.Concat(disabled)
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

        // Puts a downloaded DLL in place of the current one. The loaded DLL can't be overwritten
        // or deleted, so it is renamed and then deleted by DeleteReplaced on the next start.
        internal void Update(byte[] dll)
        {
            string download = path + DownloadSuffix;
            File.WriteAllBytes(download, dll);

            // Catches broken downloads, and ones made while GitHub was still replacing the files.
            AssemblyName assembly = AssemblyName.GetAssemblyName(download);
            if (assembly.Name != DownloadName || assembly.Version.ToString(3) != Latest)
                throw new InvalidDataException($"expected {DownloadName} {Latest}, but got {assembly.Name} {assembly.Version}");

            string replaced = path + ReplacedSuffix;
            File.Delete(replaced);
            File.Move(CurrentPath, replaced);
            try
            {
                File.Move(download, CurrentPath);
            }
            catch
            {
                File.Move(replaced, CurrentPath);
                throw;
            }

            Version = Latest;
            Updated = true;
        }

        internal static void DeleteReplaced()
        {
            foreach (string suffix in new[] { ReplacedSuffix, DownloadSuffix })
                foreach (string file in Directory.GetFiles(Paths.PluginPath, "*.dll" + suffix, SearchOption.AllDirectories))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        // Still in use by another copy of the game. It is deleted some other time.
                    }
                }
        }

        static Version Parse(string version) => System.Version.TryParse(version, out Version result) ? result : new Version();
    }
}
