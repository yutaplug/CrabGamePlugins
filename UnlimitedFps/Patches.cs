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

        static void Postfix(int __0) => Apply(__0);

        // The game can apply the saved limit before plugins are loaded, so the patch misses it.
        // If the save is not loaded yet, neither is the limit, and the patch will catch it.
        internal static void ApplySaved()
        {
            SaveManager manager = SaveManager.Instance;
            if (manager != null && manager.state != null)
                Apply(manager.state.fpsLimit);
        }

        static void Apply(int limit)
        {
            if (limit < UnlimitedFrom)
                return;

            // -1 is Unity's value for no limit. VSync still limits the frame rate if it is on.
            Application.targetFrameRate = -1;
            Plugin.Instance.Log.LogInfo("FPS limit removed");
        }
    }
}
