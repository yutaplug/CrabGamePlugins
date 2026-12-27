using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;

namespace UnlimitedFps
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "UnlimitedFps";
        public const string NAME = "UnlimitedFps";
        public const string VERSION = "1.0.0";

        internal static Plugin Instance { get; private set; }

        public override void Load()
        {
            Instance = this;
            new Harmony(GUID).PatchAll(typeof(UpdateMaxFpsPatch));
            UpdateMaxFpsPatch.ApplySaved();
            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }
}
