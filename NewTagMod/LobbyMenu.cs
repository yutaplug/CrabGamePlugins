using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnhollowerBaseLib;
using MapList = Il2CppSystem.Collections.Generic.List<Map>;
using ModeList = Il2CppSystem.Collections.Generic.List<GameModeData>;

namespace NewTagMod
{
    // The lobby creation menu. Class names are obfuscated and can change between game
    // updates, so classes are located by member names, which survived obfuscation.
    internal static class LobbyMenu
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        internal const string TagMode = "Tag";

        static Type mapManager;
        static Type modeManager;

        internal static MethodInfo SettingsStart { get; private set; }
        internal static MethodInfo MapsAndModesStart { get; private set; }

        internal static bool Find(out string missing)
        {
            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();
            Type With(params string[] properties) => types.FirstOrDefault(t => properties.All(p => t.GetProperty(p, Declared) != null));

            SettingsStart = With("serverNameField", "maxPlayers")?.GetMethod("Start", Declared);
            // Another class also has the two containers, but not the buttons.
            MapsAndModesStart = With("modeContainer", "mapContainer", "modeButton", "mapButton")?.GetMethod("Start", Declared);
            mapManager = With("maps", "playableMaps", "Instance");
            modeManager = With("allGameModes", "allPlayableGameModes", "Instance");

            var found = new (string Name, object Value)[]
            {
                ("settings tab", SettingsStart),
                ("maps and modes tab", MapsAndModesStart),
                ("map manager", mapManager),
                ("mode manager", modeManager),
            };
            missing = string.Join(", ", found.Where(f => f.Value == null).Select(f => f.Name));
            return missing == "";
        }

        // An exception must not escape into the game's own menu code.
        internal static void Try(Action action)
        {
            try
            {
                Settings.Reload();
                if (Settings.Enabled)
                    action();
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not fill in the lobby menu: {e}");
            }
        }

        internal static void FillSettings(object menu)
        {
            Type type = menu.GetType();

            ((TMP_InputField)type.GetProperty("serverNameField").GetValue(menu)).text = Settings.ServerName;
            type.GetMethod("UpdateServerName").Invoke(menu, null);

            object slider = type.GetProperty("maxPlayers").GetValue(menu);
            slider.GetType().GetMethod("SetSettings").Invoke(slider, new object[] { Settings.MaxPlayers });

            Plugin.Instance.Log.LogInfo($"Server name \"{Settings.ServerName}\", max players {Settings.MaxPlayers}");
        }

        internal static void SelectMapsAndModes()
        {
            object maps = mapManager.GetProperty("Instance").GetValue(null);
            object modes = modeManager.GetProperty("Instance").GetValue(null);

            SelectMaps((Il2CppReferenceArray<Map>)mapManager.GetProperty("maps").GetValue(maps), (MapList)mapManager.GetProperty("playableMaps").GetValue(maps));
            SelectTag((Il2CppReferenceArray<GameModeData>)modeManager.GetProperty("allGameModes").GetValue(modes), (ModeList)modeManager.GetProperty("allPlayableGameModes").GetValue(modes));
        }

        static void SelectMaps(Il2CppReferenceArray<Map> all, MapList enabled)
        {
            List<Map> selected = new();
            foreach (string name in Settings.Maps)
            {
                Map map = all.FirstOrDefault(m => MenuName(m).Equals(name, StringComparison.OrdinalIgnoreCase));
                if (map != null)
                    selected.Add(map);
                else
                    Plugin.Instance.Log.LogWarning($"No map named \"{name}\". Available: {string.Join(", ", all.Select(MenuName))}");
            }

            if (selected.Count == 0)
            {
                Plugin.Instance.Log.LogError("None of the configured maps exist, leaving the map selection unchanged.");
                return;
            }

            enabled.Clear();
            foreach (Map map in selected)
                enabled.Add(map);
            Plugin.Instance.Log.LogInfo($"Maps: {string.Join(", ", selected.Select(MenuName))}");
        }

        static void SelectTag(Il2CppReferenceArray<GameModeData> all, ModeList enabled)
        {
            GameModeData tag = all.FirstOrDefault(m => m.modeName == TagMode);
            if (tag == null)
            {
                Plugin.Instance.Log.LogError($"Tag mode not found, leaving the modes unchanged. Available: {string.Join(", ", all.Select(m => m.modeName))}");
                return;
            }

            enabled.Clear();
            enabled.Add(tag);
            Plugin.Instance.Log.LogInfo($"Mode: {tag.modeName}");
        }

        // The menu shortens "Small" to "(S)".
        static string MenuName(Map map) => map.mapName.Replace("Small", "(S)");
    }
}
