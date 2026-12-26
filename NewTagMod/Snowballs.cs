using System;
using System.Reflection;

namespace NewTagMod
{
    // Stops everyone from taking snowballs from the piles. The host hands them out, so this only works when hosting.
    internal static class Snowballs
    {
        static Type lobbyManager;
        static MethodInfo getItemByName;
        static bool failed;

        internal static MethodInfo GiveWeapon { get; private set; }

        internal static bool Find()
        {
            lobbyManager = Game.With("Instance", "GetClients", "started", "steamIdToUID");
            getItemByName = Game.With("GetItemByName", "GetItemById")?.GetMethod("GetItemByName", Game.Declared);
            GiveWeapon = Game.With("ForceGiveWeapon", "SnowballHit")?.GetMethod("ForceGiveWeapon", Game.Declared);
            return GiveWeapon != null && getItemByName != null && lobbyManager != null;
        }

        // The tagger's stick is handed out the same way, so everything else has to go through.
        internal static bool Blocked(int item)
        {
            if (failed || !Settings.Enabled || !Settings.NoSnowballs)
                return false;

            try
            {
                return ((GameModeData)Game.Get(Game.Instance(lobbyManager), "gameMode")).modeName == LobbyMenu.TagMode
                    && item == ((ItemData)getItemByName.Invoke(null, new object[] { "Snowball" })).itemID;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Instance.Log.LogError($"Snowballs can be picked up until the next start: {e}");
                return false;
            }
        }
    }
}
