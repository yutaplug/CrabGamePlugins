using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace NewTagMod
{
    // Tells everyone in the chat from how far away someone was tagged. Tags are decided by
    // the host, who can also write in the chat as the server, so this only works when hosting.
    internal static class TagDistance
    {
        const ulong Server = 1;

        static Type gameManager;
        static MethodInfo sendChatMessage;

        internal static MethodInfo TagPlayer { get; private set; }

        internal static bool Find()
        {
            Type serverSend = Game.With("TagPlayer", "SendChatMessage", "SendWinner");
            gameManager = Game.With("Instance", "GetPlayersAlive", "activePlayers");
            sendChatMessage = serverSend?.GetMethod("SendChatMessage", Game.Declared);
            TagPlayer = serverSend?.GetMethod("TagPlayer", Game.Declared);
            return TagPlayer != null && sendChatMessage != null && gameManager != null;
        }

        internal static void Announce(ulong tagger, ulong tagged)
        {
            if (!Settings.Enabled || !Settings.TagDistance)
                return;

            try
            {
                object players = Game.Get(Game.Instance(gameManager), "activePlayers");
                // The first taggers of a round are picked by the game, not tagged by someone.
                if (tagger == tagged || !Contains(players, tagger) || !Contains(players, tagged))
                    return;

                object from = Player(players, tagger), to = Player(players, tagged);
                Vector3 a = ((Component)from).transform.position, b = ((Component)to).transform.position;
                float x = a.x - b.x, y = a.y - b.y, z = a.z - b.z;
                string meters = Math.Sqrt(x * x + y * y + z * z).ToString("0.0", CultureInfo.InvariantCulture);
                sendChatMessage.Invoke(null, new object[] { Server, $"{Game.Get(from, "username")} tagged {Game.Get(to, "username")} from {meters} m" });
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Could not show the tag distance: {e}");
            }
        }

        static bool Contains(object players, ulong id) => (bool)players.GetType().GetMethod("ContainsKey").Invoke(players, new object[] { id });

        static object Player(object players, ulong id) => players.GetType().GetProperty("Item").GetValue(players, new object[] { id });
    }
}
