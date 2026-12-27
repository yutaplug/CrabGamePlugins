using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace CustomPing
{
    // Every few seconds the client reports its average ping to the lobby host, and the host
    // sends everyone's reported pings back out to fill the player list. Changing the reported
    // number therefore changes it for the whole lobby, including your own list.
    [HarmonyPatch]
    internal static class SendClientPingPatch
    {
        static MethodBase TargetMethod() => Plugin.SendClientPing;

        static void Prefix(ref int __0)
        {
            Settings.ReloadIfChanged();
            if (Settings.Enabled)
                __0 = Settings.Ping;
        }
    }

    [HarmonyPatch]
    internal static class PlayerListAwakePatch
    {
        static MethodBase TargetMethod() => AccessTools.DeclaredMethod(Plugin.PlayerListType, "Awake");

        static void Postfix(object __instance)
        {
            try
            {
                PingField.Add(__instance);
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not add the ping field: {e}");
            }
        }
    }

    [HarmonyPatch]
    internal static class UpdateListPatch
    {
        static MethodBase TargetMethod() => AccessTools.DeclaredMethod(Plugin.PlayerListType, "UpdateList");

        static void Postfix() => PingField.Refresh();
    }

    // Handles the Tab key and the inventory slots, which are on the number keys.
    [HarmonyPatch(typeof(PlayerInput), nameof(PlayerInput.AlwaysInput))]
    internal static class AlwaysInputPatch
    {
        static bool Prefix()
        {
            if (!PingField.IsTyping)
                return true;

            if (PlayerInput.CheckInputUp((int)Plugin.TabKey.GetValue(null)))
                PingField.TabReleased();
            return false;
        }
    }

    // Enter would open the chat, and Escape the pause menu.
    [HarmonyPatch]
    internal static class MenuKeysPatch
    {
        static IEnumerable<MethodBase> TargetMethods() => Plugin.MenuKeys;

        static bool Prefix() => !PingField.IsTyping;
    }
}
