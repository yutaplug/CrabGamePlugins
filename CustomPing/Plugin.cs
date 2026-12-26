using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;
using System.Linq;
using System.Reflection;

namespace CustomPing
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "CustomPing";
        public const string NAME = "CustomPing";
        public const string VERSION = "1.0.0";

        const BindingFlags DeclaredStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;

        internal static Plugin Instance { get; private set; }

        // Class names are obfuscated and can change between game updates, so the
        // method is located by its own name, which survived obfuscation.
        internal static MethodInfo SendClientPing { get; private set; }

        public override void Load()
        {
            Instance = this;
            Settings.Bind(Config);

            SendClientPing = typeof(CurrentSettings).Assembly.GetTypes()
                .Select(t => t.GetMethod("SendClientPing", DeclaredStatic, null, new[] { typeof(int) }, null))
                .FirstOrDefault(m => m != null);

            if (SendClientPing == null)
            {
                Log.LogError("SendClientPing(int) not found, the game may have been updated. Your real ping will be shown.");
                return;
            }

            new Harmony(GUID).PatchAll(typeof(SendClientPingPatch));

            Log.LogInfo($"Patched {SendClientPing.DeclaringType.Name}.{SendClientPing.Name}");
            Log.LogInfo($"Initialized [{NAME} v{VERSION}] - {Settings.Describe()}");
        }
    }
}
