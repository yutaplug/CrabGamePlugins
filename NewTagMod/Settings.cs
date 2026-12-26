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
        static ConfigEntry<bool> skipIntro;
        static ConfigEntry<bool> tagDistance;
        static ConfigEntry<bool> noSnowballs;
        static ConfigEntry<bool> nonStop;
        static ConfigEntry<float> startDelay;
        static ConfigEntry<float> freezeTime;
        static ConfigEntry<float> roundPause;

        internal static bool Enabled => enabled.Value;
        internal static string ServerName => serverName.Value;
        internal static int MaxPlayers => maxPlayers.Value;
        internal static string[] Maps => maps.Value.Split(',').Select(m => m.Trim()).Where(m => m != "").ToArray();
        internal static bool SkipIntro => skipIntro.Value;
        internal static bool TagDistance => tagDistance.Value;
        internal static bool NoSnowballs => noSnowballs.Value;
        internal static bool NonStop => nonStop.Value;
        internal static float StartDelay => startDelay.Value;
        internal static float FreezeTime => Math.Max(freezeTime.Value, 0.3f);
        internal static float RoundPause => Math.Max(roundPause.Value, 0.1f);

        internal static void Bind(ConfigFile config)
        {
            file = config;
            enabled = config.Bind("General", "Enabled", true, "Turns the whole plugin on or off. Changes to this file apply the next time the main menu loads.");
            serverName = config.Bind("General", "ServerName", "tag", "The server name.");
            maxPlayers = config.Bind("General", "MaxPlayers", 5, "The maximum number of players. Limited to what the slider in the menu allows.");
            maps = config.Bind("General", "Maps", "Mini Monke, (S) Beach, (S) Containers, Tiny Town 2, Tiny Town", "The maps to enable, separated by commas and named as in the menu. All other maps are disabled.");
            skipIntro = config.Bind("General", "SkipIntro", true, "Skip the camera view with the map name and rules at the start of a round. Works in every lobby, but only for you.");
            tagDistance = config.Bind("General", "TagDistance", true, "In lobbies you host: write in the chat from how many meters away someone was tagged. Everyone sees it.");
            noSnowballs = config.Bind("General", "NoSnowballs", true, "In lobbies you host: nobody can pick up snowballs while playing tag.");
            nonStop = config.Bind("NonStop", "Enabled", true, "In lobbies you host: start as soon as someone joins, skip the win screen and start again without returning to the lobby.");
            startDelay = config.Bind("NonStop", "StartDelay", 0f, "Seconds between someone joining and the game starting.");
            freezeTime = config.Bind("NonStop", "FreezeTime", 0f, "Seconds everyone stays frozen at the start of a round, counted from when the last player has loaded. At least 0.3, so that the other players' games keep up.");
            roundPause = config.Bind("NonStop", "RoundPause", 0.5f, "Seconds between the end of a round and the next one loading.");
        }

        internal static void Reload() => file.Reload();
    }
}
