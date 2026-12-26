using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace NewTagMod
{
    // Keeps the game going without the lobby or the win screen. Only the host decides
    // when rounds start and end, so this does nothing in other people's lobbies.
    internal static class NonStop
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const int MinPlayers = 2;

        static Type gameLoop;
        static Type lobbyManager;
        static Type gameManager;
        static Type steamManager;
        static PropertyInfo clientPlaying;

        static bool starting;
        static bool failed;
        static float enoughPlayersSince = -1;

        internal static MethodInfo RestartLobby { get; private set; }
        internal static MethodInfo SendWinner { get; private set; }
        internal static MethodInfo GetPlayersAlive { get; private set; }

        internal static bool Find(out string missing)
        {
            Type[] types = typeof(CurrentSettings).Assembly.GetTypes();
            Type With(params string[] members) => types.FirstOrDefault(t => members.All(m => t.GetMember(m, Declared).Length > 0));

            gameLoop = With("Instance", "StartGames", "RestartLobby", "gameModesAvailable");
            lobbyManager = With("Instance", "GetClients", "started", "steamIdToUID");
            gameManager = With("Instance", "GetPlayersAlive", "activePlayers");
            steamManager = With("Instance", "IsLobbyOwner", "originalLobbyOwnerId");

            RestartLobby = gameLoop?.GetMethod("RestartLobby", Declared);
            GetPlayersAlive = gameManager?.GetMethod("GetPlayersAlive", Declared);
            SendWinner = With("SendWinner", "SendModeState")?.GetMethod("SendWinner", Declared);
            // Whether the client plays or spectates. The first boolean of the class, its name was lost to obfuscation.
            clientPlaying = lobbyManager?.GetMethod("GetClients", Declared).ReturnType.GetGenericArguments()[0].GetProperty("field_Public_Boolean_0", Declared);

            var found = new (string Name, object Value)[]
            {
                ("game loop", RestartLobby),
                ("lobby manager", lobbyManager),
                ("game manager", GetPlayersAlive),
                ("Steam manager", steamManager),
                ("win screen", SendWinner),
                ("client state", clientPlaying),
            };
            missing = string.Join(", ", found.Where(f => f.Value == null).Select(f => f.Name));
            return missing == "";
        }

        static object Instance(Type type) => type.GetProperty("Instance").GetValue(null);

        static object Get(object instance, string property) => instance.GetType().GetProperty(property).GetValue(instance);

        static int Count(object dictionary) => (int)Get(dictionary, "Count");

        static bool Active => Settings.Enabled && Settings.NonStop
            && (bool)steamManager.GetMethod("IsLobbyOwner").Invoke(Instance(steamManager), null);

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
            object game = Instance(gameManager);
            if (!Active || (bool)Get(Instance(lobbyManager), "started") || Count(Get(game, "activePlayers")) < MinPlayers)
            {
                enoughPlayersSince = -1;
                return false;
            }

            if (enoughPlayersSince < 0)
                enoughPlayersSince = Time.unscaledTime;
            if (Time.unscaledTime - enoughPlayersSince < Settings.StartDelay)
                return false;

            enoughPlayersSince = -1;
            StartGame();
            return true;
        });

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
            RestartLobby.Invoke(Instance(gameLoop), null);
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
                gameLoop.GetMethod("StartGames").Invoke(Instance(gameLoop), null);
            }
            finally
            {
                starting = false;
            }

            // The game keeps players who were eliminated or joined late as spectators, unless it starts from the lobby.
            object clients = lobbyManager.GetMethod("GetClients").Invoke(Instance(lobbyManager), null);
            foreach (object client in (System.Collections.IEnumerable)clients)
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
