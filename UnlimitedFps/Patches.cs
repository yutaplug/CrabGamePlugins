using HarmonyLib;
using UnityEngine;

namespace UnlimitedFps
{
    // The only place where the game sets its frame rate limit. Called with the
    // saved limit at launch, and again whenever the slider in the settings moves.
    [HarmonyPatch(typeof(CurrentSettings), nameof(CurrentSettings.UpdateMaxFps))]
    internal static class UpdateMaxFpsPatch
    {
        // Lower limits keep working, so the frame rate can still be capped.
        const int UnlimitedFrom = 500;

        static void Postfix(int __0)
        {
            if (__0 < UnlimitedFrom)
                return;

            // -1 is Unity's value for no limit. VSync still limits the frame rate if it is on.
            Application.targetFrameRate = -1;
            Plugin.Instance.Log.LogInfo("FPS limit removed");
        }
    }
}
