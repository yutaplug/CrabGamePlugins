using HarmonyLib;
using System;
using System.Reflection;

namespace NewTagMod
{
    // The "Settings" tab, which is the first one shown.
    [HarmonyPatch]
    internal static class LobbySettingsStartPatch
    {
        static MethodBase TargetMethod() => LobbyMenu.SettingsStart;

        // Runs after the game has set up the fields, so its defaults don't overwrite ours.
        static void Postfix(object __instance) => LobbyMenu.Try(() =>
        {
            LobbyMenu.FillSettings(__instance);
            LobbyMenu.SelectMapsAndModes();
        });
    }

    // The "Maps & Modes" tab. Its checkboxes are created from the enabled maps and modes, so those are set first.
    [HarmonyPatch]
    internal static class MapsAndModesStartPatch
    {
        static MethodBase TargetMethod() => LobbyMenu.MapsAndModesStart;

        static void Prefix() => LobbyMenu.Try(LobbyMenu.SelectMapsAndModes);
    }

    [HarmonyPatch(typeof(GameModeWaiting), nameof(GameModeWaiting.Update))]
    internal static class LobbyUpdatePatch
    {
        static void Postfix() => NonStop.InLobby();
    }

    // After a round, before the next one loads.
    [HarmonyPatch(typeof(GameMode), nameof(GameMode.EndRound))]
    internal static class RoundEndPatch
    {
        static void Postfix(GameMode __instance) => NonStop.ShortenPause(__instance);
    }

    // After the last round, before the win screen.
    [HarmonyPatch(typeof(GameMode), nameof(GameMode.GameOver))]
    internal static class GameOverPatch
    {
        static void Postfix(GameMode __instance) => NonStop.ShortenPause(__instance);
    }

    [HarmonyPatch]
    internal static class WinScreenPatch
    {
        static MethodBase TargetMethod() => NonStop.SendWinner;

        static bool Prefix() => !NonStop.SkipWinner();
    }

    [HarmonyPatch]
    internal static class ReturnToLobbyPatch
    {
        static MethodBase TargetMethod() => NonStop.RestartLobby;

        static bool Prefix() => !NonStop.SkipLobby();
    }

    [HarmonyPatch]
    internal static class PlayersAlivePatch
    {
        static MethodBase TargetMethod() => NonStop.GetPlayersAlive;

        static void Postfix(ref int __result) => NonStop.CountEveryone(ref __result);
    }
}
