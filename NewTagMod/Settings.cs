using BepInEx.Configuration;
using System;
using System.Linq;

namespace NewTagMod
{
    // BepInEx/config/NewTagMod.cfg
    internal static class Settings
    {
        static ConfigFile file;
        static ConfigEntry<bool> enabled;
        static ConfigEntry<string> serverName;
        static ConfigEntry<int> maxPlayers;
        static ConfigEntry<string> maps;
        static ConfigEntry<bool> nonStop;
        static ConfigEntry<float> startDelay;
        static ConfigEntry<float> roundPause;

        internal static bool Enabled => enabled.Value;
        internal static string ServerName => serverName.Value;
        internal static int MaxPlayers => maxPlayers.Value;
        internal static string[] Maps => maps.Value.Split(',').Select(m => m.Trim()).Where(m => m != "").ToArray();
        internal static bool NonStop => nonStop.Value;
        internal static float StartDelay => startDelay.Value;
        internal static float RoundPause => Math.Max(roundPause.Value, 0.1f);

        internal static void Bind(ConfigFile config)
        {
            file = config;
            enabled = config.Bind("General", "Enabled", true, "Turns the whole plugin on or off. Changes to this file apply the next time the main menu loads.");
            serverName = config.Bind("General", "ServerName", "tag", "The server name.");
            maxPlayers = config.Bind("General", "MaxPlayers", 5, "The maximum number of players. Limited to what the slider in the menu allows.");
            maps = config.Bind("General", "Maps", "Mini Monke, (S) Beach, (S) Containers, Tiny Town 2, Tiny Town", "The maps to enable, separated by commas and named as in the menu. All other maps are disabled.");
            nonStop = config.Bind("NonStop", "Enabled", true, "In lobbies you host: start as soon as someone joins, skip the win screen and start again without returning to the lobby.");
            startDelay = config.Bind("NonStop", "StartDelay", 3f, "Seconds between someone joining and the game starting.");
            roundPause = config.Bind("NonStop", "RoundPause", 2f, "Seconds between the end of a round and the next one loading.");
        }

        internal static void Reload() => file.Reload();
    }
}
