using HarmonyLib;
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
}
