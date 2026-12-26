using System;
using System.Linq;
using System.Reflection;
using UnhollowerBaseLib;
using UnityEngine;

namespace NewTagMod
{
    // Keeps the game going without the lobby or the win screen. Only the host decides
    // when rounds start and end, so this does nothing in other people's lobbies.
    internal static class NonStop
    {
        const int MinPlayers = 2;
        const int Freeze = 0;
        const float LoadingLimit = 10;

        static Type gameLoop;
        static Type lobbyManager;
        static Type gameManager;
        static Type steamManager;
        static PropertyInfo clientPlaying;
        static PropertyInfo slots;
        static MethodInfo sendTimer;

        static bool starting;
        static bool failed;
        static float enoughPlayersSince = -1;

        internal static MethodInfo RestartLobby { get; private set; }
        internal static MethodInfo SendWinner { get; private set; }
        internal static MethodInfo GetPlayersAlive { get; private set; }

        internal static bool Find(out string missing)
        {
            gameLoop = Game.With("Instance", "StartGames", "RestartLobby", "gameModesAvailable");
            lobbyManager = Game.With("Instance", "GetClients", "started", "steamIdToUID");
            gameManager = Game.With("Instance", "GetPlayersAlive", "activePlayers");
            steamManager = Game.With("Instance", "IsLobbyOwner", "originalLobbyOwnerId");

            RestartLobby = gameLoop?.GetMethod("RestartLobby", Game.Declared);
            GetPlayersAlive = gameManager?.GetMethod("GetPlayersAlive", Game.Declared);
            SendWinner = Game.With("SendWinner", "SendModeState")?.GetMethod("SendWinner", Game.Declared);
            sendTimer = SendWinner?.DeclaringType.GetMethod("SendGameModeTimer", new[] { typeof(float), typeof(int) });
            // Whether the client plays or spectates. The first boolean of the class, its name was lost to obfuscation.
            clientPlaying = lobbyManager?.GetMethod("GetClients", Game.Declared).ReturnType.GetGenericArguments()[0].GetProperty("field_Public_Boolean_0", Game.Declared);
            // The Steam id in each slot of GetClients, or 0 if it is free.
            slots = lobbyManager?.GetProperties(Game.Declared).FirstOrDefault(p => p.PropertyType == typeof(Il2CppStructArray<ulong>));

            var found = new (string Name, object Value)[]
            {
                ("game loop", RestartLobby),
                ("lobby manager", lobbyManager),
                ("game manager", GetPlayersAlive),
                ("Steam manager", steamManager),
                ("win screen", SendWinner),
                ("round timer", sendTimer),
                ("client state", clientPlaying),
                ("client slots", slots),
            };
            missing = string.Join(", ", found.Where(f => f.Value == null).Select(f => f.Name));
            return missing == "";
        }

        static int Count(object dictionary) => (int)Game.Get(dictionary, "Count");

        static bool Active => Settings.Enabled && Settings.NonStop
            && (bool)steamManager.GetMethod("IsLobbyOwner").Invoke(Game.Instance(steamManager), null);

        static int PlayersInLobby => Count(lobbyManager.GetProperty("steamIdToUID").GetValue(null));

        // An exception must not escape into the game's own code. After a failure the game goes on as usual.
        static bool Try(Func<bool> action)
        {
            if (failed)
                return false;

            try
            {
                return action();
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Instance.Log.LogError($"Non-stop mode is off until the next start: {e}");
                return false;
            }
        }

        // Called every frame while in the lobby. Players count once they have spawned.
        internal static void InLobby() => Try(() =>
        {
            object game = Game.Instance(gameManager);
            if (!Active || (bool)Game.Get(Game.Instance(lobbyManager), "started") || Count(Game.Get(game, "activePlayers")) < MinPlayers)
            {
                enoughPlayersSince = -1;
                return false;
            }

            if (enoughPlayersSince < 0)
                enoughPlayersSince = Time.unscaledTime;
            float waited = Time.unscaledTime - enoughPlayersSince;
            // Whoever is still loading the lobby would briefly appear in the first round while on the lobby map.
            bool loading = Count(Game.Get(game, "activePlayers")) < PlayersInLobby;
            if (waited < Settings.StartDelay || (loading && waited < LoadingLimit))
                return false;

            enoughPlayersSince = -1;
            StartGame();
            return true;
        });

        // Called every frame during a round. Ends the countdown at the start once everyone has spawned. Whoever
        // spawns after it would only spectate, so while someone is loading the normal countdown keeps running.
        internal static void DuringRound(GameMode mode) => Try(() =>
        {
            if (Convert.ToInt32(Game.Get(mode, "modeState")) != Freeze || mode.GetFreezeTime() <= Settings.FreezeTime || !Active || !EveryoneSpawned())
                return false;
            // Other players close the intro when their countdown is almost over, so they need to see that too.
            sendTimer.Invoke(null, new object[] { Settings.FreezeTime, Freeze });
            mode.SetGameModeTimer(Settings.FreezeTime, -1);
            Plugin.Instance.Log.LogInfo($"Round on {((Map)Game.Get(Game.Instance(lobbyManager), "map")).mapName} with {Count(Game.Get(Game.Instance(gameManager), "activePlayers"))} of {PlayersInLobby} players");
            return true;
        });

        static bool EveryoneSpawned()
        {
            object lobby = Game.Instance(lobbyManager);
            Il2CppStructArray<ulong> ids = (Il2CppStructArray<ulong>)slots.GetValue(lobby);
            int playing = Clients(lobby).Where((client, i) => ids[i] != 0 && client != null && (bool)clientPlaying.GetValue(client)).Count();
            return Count(Game.Get(Game.Instance(gameManager), "activePlayers")) >= Math.Max(playing, 1);
        }

        static object[] Clients(object lobby) => ((System.Collections.IEnumerable)lobbyManager.GetMethod("GetClients").Invoke(lobby, null)).Cast<object>().ToArray();

        // The host's timer decides when the next round loads. -1 is not a state, so only the timer changes.
        internal static void ShortenPause(GameMode mode) => Try(() =>
        {
            if (!Active || mode.TryCast<GameModeWaiting>() != null)
                return false;
            mode.SetGameModeTimer(Settings.RoundPause, -1);
            return true;
        });

        // Instead of the win screen. Returns whether it was replaced.
        internal static bool SkipWinner() => Try(() =>
        {
            if (!Active)
                return false;
            // Starts a new game, or returns to the lobby if there is nobody left to play with.
            RestartLobby.Invoke(Game.Instance(gameLoop), null);
            return true;
        });

        // Instead of returning to the lobby. Returns whether it was replaced.
        internal static bool SkipLobby() => Try(() =>
        {
            if (!Active || PlayersInLobby < MinPlayers)
                return false;
            StartGame();
            return true;
        });

        static void StartGame()
        {
            starting = true;
            try
            {
                gameLoop.GetMethod("StartGames").Invoke(Game.Instance(gameLoop), null);
            }
            finally
            {
                starting = false;
            }

            // The game keeps players who were eliminated or joined late as spectators, unless it starts from the lobby.
            foreach (object client in Clients(Game.Instance(lobbyManager)))
                if (client != null)
                    clientPlaying.SetValue(client, true);

            Plugin.Instance.Log.LogInfo($"Started a new game with {PlayersInLobby} players");
        }

        // The game picks the mode and map size from the players alive, but when restarting everyone plays again.
        internal static void CountEveryone(ref int alive)
        {
            if (starting)
                alive = PlayersInLobby;
        }
    }
}
