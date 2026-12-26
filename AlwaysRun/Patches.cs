using HarmonyLib;
using System;
using System.Reflection;

namespace AlwaysRun
{
    // Every frame the game passes the pressed keys to the player movement here.
    [HarmonyPatch]
    internal static class SetInputPatch
    {
        static MethodBase TargetMethod() => Plugin.SetInput;

        static void Prefix(ref bool __3)
        {
            if (Plugin.Enabled.Value)
                __3 = true;
        }
    }

    [HarmonyPatch]
    internal static class SettingsStartPatch
    {
        static MethodBase TargetMethod() => Plugin.SettingsStart;

        static void Postfix(object __instance)
        {
            try
            {
                SettingsOption.Add(__instance);
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not add the settings option: {e}");
            }
        }
    }
}
