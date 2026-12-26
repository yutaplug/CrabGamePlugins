using BepInEx;
using BepInEx.Configuration;
using BepInEx.IL2CPP;

namespace SohIsGay
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public sealed class Plugin : BasePlugin
    {
        public const string GUID = "SohIsGay";
        public const string NAME = "SohIsGay";
        public const string VERSION = "1.0.0";

        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<string> Text { get; private set; }
        internal static ConfigEntry<int> FontSize { get; private set; }

        public override void Load()
        {
            Instance = this;
            Text = Config.Bind("General", "Text", "soh is gay", "The text shown all over the start menu. Restart the game after changing it.");
            FontSize = Config.Bind("General", "FontSize", 28, new ConfigDescription("Text size in pixels. Restart the game after changing it.", new AcceptableValueRange<int>(12, 200)));

            if (!StartMenu.Find())
            {
                Log.LogError("Start menu class not found, the game may have been updated. No text will be shown.");
                return;
            }

            AddComponent<Ticker>();
            Log.LogInfo($"Initialized [{NAME} v{VERSION}]");
        }
    }
}
