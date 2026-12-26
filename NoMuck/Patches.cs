using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Il2CppStringList = Il2CppSystem.Collections.Generic.List<string>;

namespace NoMuck
{
    // ProfanityFilterString(string) -> string: hand back the original text untouched.
    [HarmonyPatch]
    internal static class ProfanityFilterStringPatch
    {
        static bool Prepare() => NoMuck.ProfanityFilterType != null;

        static MethodBase TargetMethod() => AccessTools.DeclaredMethod(NoMuck.ProfanityFilterType, "ProfanityFilterString");

        static bool Prefix(string __0, ref string __result)
        {
            __result = __0;
            return false;
        }
    }

    // Both the chat box and the profanity filter load their word list (from the profanityList TextAsset) on Awake.
    // Emptying it afterwards leaves nothing to censor, whichever code path does the replacing.
    [HarmonyPatch]
    internal static class ClearWordListsPatch
    {
        const string WordListProperty = "field_Private_List_1_String_0";

        static bool Prepare() => NoMuck.ChatBoxType != null || NoMuck.ProfanityFilterType != null;

        static IEnumerable<MethodBase> TargetMethods()
            => new[] { NoMuck.ChatBoxType, NoMuck.ProfanityFilterType }
                .Where(t => t != null)
                .Select(t => (MethodBase)AccessTools.DeclaredMethod(t, "Awake"))
                .Where(m => m != null);

        static void Postfix(object __instance)
        {
            PropertyInfo property = AccessTools.DeclaredProperty(__instance.GetType(), WordListProperty);
            if (property?.GetValue(__instance) is not Il2CppStringList words)
                return;

            List<string> sample = new();
            for (int i = 0; i < words.Count && i < 5; i++)
                sample.Add(words[i]);

            NoMuck.Instance.Log.LogInfo($"{__instance.GetType().Name}.Awake: clearing word list ({words.Count} entries, e.g. {string.Join(", ", sample)})");
            words.Clear();
        }
    }
}
