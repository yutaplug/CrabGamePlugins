using BepInEx;
using BepInEx.Configuration;
using BepInEx.IL2CPP;

namespace FpsCounter
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "FpsCounter";
        public const string NAME = "FpsCounter";
        public const string VERSION = "1.0.0";

        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<int> FontSize { get; private set; }

        public override void Load()
        {
            Instance = this;
            FontSize = Config.Bind("General", "FontSize", 24, new ConfigDescription("Text size in pixels. Restart the game after changing it.", new AcceptableValueRange<int>(8, 200)));

            AddComponent<Ticker>();
            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }
}
