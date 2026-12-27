using BepInEx.Configuration;
using System;
using System.IO;

namespace CustomPing
{
    // BepInEx/config/CustomPing.cfg
    internal static class Settings
    {
        static ConfigFile file;
        static ConfigEntry<bool> enabled;
        static ConfigEntry<int> ping;
        static DateTime lastWrite;

        internal static bool Enabled
        {
            get => enabled.Value;
            set => Save(enabled, value);
        }

        internal static int Ping
        {
            get => ping.Value;
            set => Save(ping, value);
        }

        internal static string Describe() => Enabled ? $"showing ping {Ping}" : "disabled, showing real ping";

        internal static void Bind(ConfigFile config)
        {
            file = config;
            enabled = config.Bind("General", "Enabled", true, "Show the custom ping instead of your real one.");
            ping = config.Bind("General", "Ping", 69, "The ping shown next to your name in the player list (Tab). Whole numbers only, negatives work too. Can also be changed in game, at the top of the player list. Changes apply in game within a few seconds of saving this file.");
            lastWrite = File.GetLastWriteTimeUtc(file.ConfigFilePath);
        }

        // Setting a value also writes the file, which is not an edit to pick up.
        static void Save<T>(ConfigEntry<T> entry, T value)
        {
            entry.Value = value;
            lastWrite = File.GetLastWriteTimeUtc(file.ConfigFilePath);
        }

        // Picks up edits made to the config file while the game is running.
        internal static void ReloadIfChanged()
        {
            try
            {
                DateTime write = File.GetLastWriteTimeUtc(file.ConfigFilePath);
                if (write == lastWrite)
                    return;

                file.Reload();
                lastWrite = write;
                Plugin.Instance.Log.LogInfo($"Config reloaded - {Describe()}");
            }
            catch (IOException)
            {
                // The editor is still saving the file, or it was deleted. Try again on the next ping.
            }
        }
    }
}
