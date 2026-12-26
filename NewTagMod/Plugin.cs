using BepInEx;
using BepInEx.IL2CPP;
using HarmonyLib;

namespace NewTagMod
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "NewTagMod";
        public const string NAME = "NewTagMod";
        public const string VERSION = "1.0.0";

        internal static Plugin Instance { get; private set; }

        public override void Load()
        {
            Instance = this;
            Settings.Bind(Config);

            if (!LobbyMenu.Find(out string missing))
            {
                Log.LogError($"Not found: {missing}. The game may have been updated. Nothing will be filled in.");
                return;
            }

            Harmony harmony = new(GUID);
            harmony.PatchAll(typeof(LobbySettingsStartPatch));
            harmony.PatchAll(typeof(MapsAndModesStartPatch));

            if (NonStop.Find(out missing))
            {
                harmony.PatchAll(typeof(LobbyUpdatePatch));
                harmony.PatchAll(typeof(RoundUpdatePatch));
                harmony.PatchAll(typeof(RoundEndPatch));
                harmony.PatchAll(typeof(GameOverPatch));
                harmony.PatchAll(typeof(WinScreenPatch));
                harmony.PatchAll(typeof(ReturnToLobbyPatch));
                harmony.PatchAll(typeof(PlayersAlivePatch));
            }
            else
                Log.LogError($"Not found: {missing}. The game may have been updated. Non-stop mode is unavailable.");

            if (Intro.Find())
                harmony.PatchAll(typeof(IntroPatch));
            else
                Log.LogError("Intro not found. The game may have been updated. It will not be skipped.");

            if (TagDistance.Find())
                harmony.PatchAll(typeof(TagPatch));
            else
                Log.LogError("Tags or chat not found. The game may have been updated. Tag distances will not be shown.");

            if (Snowballs.Find())
                harmony.PatchAll(typeof(SnowballPatch));
            else
                Log.LogError("Snowballs not found. The game may have been updated. They can still be picked up.");

            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }
}
