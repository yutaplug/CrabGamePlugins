using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace PluginManager
{
    // Updates the plugins from the latest release on GitHub. Only the downloads run in
    // the background, everything else happens in Poll on the game's own thread.
    internal static class Updater
    {
        const string Source = "https://github.com/yutaplug/CrabGamePlugins/releases/download/latest/";

        // Made by the build workflow. One "<name> <version>" per line.
        const string VersionList = "versions.txt";

        static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

        static Task download;
        static Action downloaded;

        internal static bool Busy => download != null;
        internal static string Status { get; private set; } = "Updates not checked";
        internal static List<PluginFile> Available => PluginFile.All.Where(p => p.HasUpdate).ToList();

        internal static void Check()
        {
            Task<string> list = Task.Run(() => http.GetStringAsync(Source + VersionList));
            Start(list, "Checking for updates...", "Could not check for updates", () =>
            {
                Dictionary<string, string> versions = list.Result.Split('\n')
                    .Select(line => line.Trim().Split(' '))
                    .Where(parts => parts.Length == 2)
                    .ToDictionary(parts => parts[0], parts => parts[1]);

                foreach (PluginFile plugin in PluginFile.All)
                    if (plugin.DownloadName != null && versions.TryGetValue(plugin.DownloadName, out string version))
                        plugin.Latest = version;

                int count = Available.Count;
                Status = count == 0 ? "Everything is up to date" : count == 1 ? "1 update available" : $"{count} updates available";
                Plugin.Instance.Log.LogInfo(Status);
            });
        }

        internal static void UpdateAll()
        {
            List<PluginFile> plugins = Available;
            Task<byte[][]> dlls = Task.Run(() => Task.WhenAll(plugins.Select(p => http.GetByteArrayAsync($"{Source}{p.DownloadName}.dll"))));
            Start(dlls, "Downloading...", "Could not download the updates", () =>
            {
                bool failed = false;
                for (int i = 0; i < plugins.Count; i++)
                {
                    try
                    {
                        plugins[i].Update(dlls.Result[i]);
                        Plugin.Instance.Log.LogInfo($"Updated {plugins[i].Name} to {plugins[i].Version}");
                    }
                    catch (Exception e)
                    {
                        failed = true;
                        Plugin.Instance.Log.LogError($"Could not update {plugins[i].Name}: {e.Message}");
                    }
                }
                Status = failed ? "Some updates failed" : "Restart the game to finish";
            });
        }

        static void Start(Task task, string status, string failure, Action done)
        {
            download = task;
            Status = status;
            downloaded = () =>
            {
                try
                {
                    task.GetAwaiter().GetResult();
                    done();
                }
                catch (Exception e)
                {
                    Status = failure;
                    Plugin.Instance.Log.LogWarning($"{failure}: {e.GetBaseException().Message}");
                }
            };
            PluginsTab.Refresh();
        }

        // Called every frame.
        internal static void Poll()
        {
            if (download == null || !download.IsCompleted)
                return;

            download = null;
            downloaded();
            PluginsTab.Refresh();
        }
    }
}
