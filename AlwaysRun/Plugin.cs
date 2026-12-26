using BepInEx;
using BepInEx.Configuration;
using BepInEx.IL2CPP;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace AlwaysRun
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "AlwaysRun";
        public const string NAME = "AlwaysRun";
        public const string VERSION = "1.0.0";

        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<bool> Enabled { get; private set; }

        // Class names are obfuscated and can change between game updates, so
        // everything is located by member names, which survived obfuscation.
        internal static MethodInfo SetInput { get; private set; }
        internal static MethodInfo SettingsStart { get; private set; }

        public override void Load()
        {
            Instance = this;
            Enabled = Config.Bind("General", "Enabled", true, "Always run without holding the run key. Can also be changed in game under Settings > Controls.");

            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();

            // SetInput(movement, crouching, jumping, sprinting) on the player movement class.
            SetInput = types.Select(t => t.GetMethod("SetInput", Declared))
                .FirstOrDefault(m => m != null && m.GetParameters().Length == 4 && m.GetParameters()[3].ParameterType == typeof(bool));

            SettingsStart = types
                .FirstOrDefault(t => t.GetProperty("holdCrouch", Declared) != null && t.GetProperty("backBtn", Declared) != null)
                ?.GetMethod("Start", Declared);

            if (SetInput == null)
            {
                Log.LogError("SetInput not found, the game may have been updated. Always run will not work.");
                return;
            }

            Harmony harmony = new(GUID);
            harmony.PatchAll(typeof(SetInputPatch));

            if (SettingsStart != null)
                harmony.PatchAll(typeof(SettingsStartPatch));
            else
                Log.LogWarning("Settings menu not found, the option will only be available in the config file.");

            Log.LogInfo($"Initialized [{NAME} v{VERSION}] - always run is {(Enabled.Value ? "on" : "off")}");
        }
    }
}
