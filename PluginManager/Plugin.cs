using BepInEx;
using BepInEx.Configuration;
using BepInEx.IL2CPP;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace PluginManager
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "PluginManager";
        public const string NAME = "PluginManager";
        public const string VERSION = "1.0.1";

        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        internal static Plugin Instance { get; private set; }

        // Class names are obfuscated and can change between game updates, so
        // classes are located by member names, which survived obfuscation.
        internal static MethodInfo SettingsStart { get; private set; }
        internal static Type TabsType { get; private set; }

        public override void Load()
        {
            Instance = this;
            ConfigEntry<bool> checkForUpdates = Config.Bind("General", "CheckForUpdates", true, "Check GitHub for new versions when the game starts. They are only installed when you click \"Update all\" in the Plugins tab.");
            PluginFile.DeleteReplaced();

            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();
            Type With(params string[] properties) => types.FirstOrDefault(t => properties.All(p => t.GetProperty(p, Declared) != null));

            SettingsStart = With("holdCrouch", "backBtn")?.GetMethod("Start", Declared);
            TabsType = With("settingMenus", "btns");

            if (SettingsStart == null || TabsType == null)
            {
                Log.LogError("Settings menu not found, the game may have been updated. The Plugins tab will not be added.");
                return;
            }

            new Harmony(GUID).PatchAll(typeof(SettingsStartPatch));
            AddComponent<Ticker>();
            if (checkForUpdates.Value)
                Updater.Check();
            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }

    [HarmonyPatch]
    internal static class SettingsStartPatch
    {
        static MethodBase TargetMethod() => Plugin.SettingsStart;

        static void Postfix(object __instance)
        {
            try
            {
                PluginsTab.Add(__instance);
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not add the Plugins tab: {e}");
            }
        }
    }
}
