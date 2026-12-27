using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CustomPing
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "CustomPing";
        public const string NAME = "CustomPing";
        public const string VERSION = "1.0.1";

        const BindingFlags DeclaredStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        internal static Plugin Instance { get; private set; }

        // Class names are obfuscated and can change between game updates, so the
        // method is located by its own name, which survived obfuscation.
        internal static MethodInfo SendClientPing { get; private set; }

        // The player list (Tab), located by its member names for the same reason.
        internal static Type PlayerListType { get; private set; }

        // The key for the player list, and the chat and pause menu methods that check their own keys.
        internal static PropertyInfo TabKey { get; private set; }
        internal static List<MethodInfo> MenuKeys { get; private set; }

        public override void Load()
        {
            Instance = this;
            Settings.Bind(Config);

            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();
            SendClientPing = types
                .Select(t => t.GetMethod("SendClientPing", DeclaredStatic, null, new[] { typeof(int) }, null))
                .FirstOrDefault(m => m != null);

            if (SendClientPing == null)
            {
                Log.LogError("SendClientPing(int) not found, the game may have been updated. Your real ping will be shown.");
                return;
            }

            Harmony harmony = new(GUID);
            harmony.PatchAll(typeof(SendClientPingPatch));

            Type With(params string[] properties) => types.FirstOrDefault(t => properties.All(p => t.GetProperty(p, Declared) != null));
            PlayerListType = With("contentParent", "namePrefab");
            TabKey = types.Select(t => t.GetProperty("status", DeclaredStatic)).FirstOrDefault(p => p?.PropertyType == typeof(int));
            MenuKeys = new[] { With("messages", "inputField"), With("pauseOverlay") }
                .Select(t => t?.GetMethod("Update", Declared))
                .ToList();

            // All or nothing, because without the key patches typing a ping would also control the game.
            if (PlayerListType?.GetMethod("Awake", Declared) != null && PlayerListType.GetMethod("UpdateList", Declared) != null
                && TabKey != null && MenuKeys.All(m => m != null))
            {
                harmony.PatchAll(typeof(PlayerListAwakePatch));
                harmony.PatchAll(typeof(UpdateListPatch));
                harmony.PatchAll(typeof(AlwaysInputPatch));
                harmony.PatchAll(typeof(MenuKeysPatch));
                AddComponent<Ticker>();
            }
            else
                Log.LogWarning("Player list not found, the ping can only be changed in the config file.");

            Log.LogInfo($"Patched {SendClientPing.DeclaringType.Name}.{SendClientPing.Name}");
            Log.LogInfo($"Initialized [{NAME} v{VERSION}] - {Settings.Describe()}");
        }
    }
}
