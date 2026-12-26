using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace NoMuck
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class NoMuck : BasePlugin
    {
        public const string GUID = "NoMuck";
        public const string NAME = "NoMuck";
        public const string VERSION = "1.0.0";

        internal static NoMuck Instance { get; private set; }

        // Crab Game's class names are obfuscated and can change between game updates,
        // so the chat and profanity filter classes are located by the member names that survived.
        internal static Type ChatBoxType { get; private set; }
        internal static Type ProfanityFilterType { get; private set; }

        public override void Load()
        {
            Instance = this;

            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();
            ChatBoxType = types.FirstOrDefault(t => AccessTools.DeclaredMethod(t, "AppendMessage") != null && AccessTools.DeclaredProperty(t, "profanityList") != null);
            ProfanityFilterType = types.FirstOrDefault(t => AccessTools.DeclaredMethod(t, "ProfanityFilterString") != null);

            Log.LogInfo($"ChatBox type: {ChatBoxType?.Name ?? "NOT FOUND"}");
            Log.LogInfo($"Profanity filter type: {ProfanityFilterType?.Name ?? "NOT FOUND"}");

            Harmony harmony = new(GUID);
            harmony.PatchAll(typeof(ProfanityFilterStringPatch));
            harmony.PatchAll(typeof(ClearWordListsPatch));

            Diagnostics.LogChatXrefs();

            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }
}
