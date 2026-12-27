using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace CopyProfileLink
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "CopyProfileLink";
        public const string NAME = "CopyProfileLink";
        public const string VERSION = "1.0.0";

        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        internal static Plugin Instance { get; private set; }

        // The window behind the three dots in the player list. Its class name is obfuscated and can
        // change between game updates, so it is located by member names, which survived obfuscation.
        internal static Type WindowType { get; private set; }

        // The Steam ID of the player the window is open for. Its name is lost, but it is the only number.
        internal static PropertyInfo SteamId { get; private set; }

        public override void Load()
        {
            Instance = this;

            WindowType = typeof(CurrentSettings).Assembly.GetTypes()
                .FirstOrDefault(t => t.GetProperty("muteText", Declared) != null && t.GetProperty("banBtn", Declared) != null);
            SteamId = WindowType?.GetProperties(Declared).FirstOrDefault(p => p.PropertyType == typeof(ulong));

            if (SteamId == null || WindowType.GetMethod("Awake", Declared) == null || WindowType.GetMethod("Show", Declared) == null)
            {
                Log.LogError("Manage player window not found, the game may have been updated. The button will not be added.");
                return;
            }

            Harmony harmony = new(GUID);
            harmony.PatchAll(typeof(AwakePatch));
            harmony.PatchAll(typeof(ShowPatch));
            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }

    [HarmonyPatch]
    internal static class AwakePatch
    {
        static MethodBase TargetMethod() => AccessTools.DeclaredMethod(Plugin.WindowType, "Awake");

        static void Postfix(object __instance)
        {
            try
            {
                CopyButton.Add(__instance);
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not add the button: {e}");
            }
        }
    }

    [HarmonyPatch]
    internal static class ShowPatch
    {
        static MethodBase TargetMethod() => AccessTools.DeclaredMethod(Plugin.WindowType, "Show");

        static void Postfix() => CopyButton.ResetText();
    }
}
