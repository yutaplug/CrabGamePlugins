using System;
using UnityEngine;

namespace PluginManager
{
    // Drives the updater. Kept minimal because this class is injected into IL2CPP.
    public sealed class Ticker : MonoBehaviour
    {
        public Ticker(IntPtr pointer) : base(pointer) { }

        void Update()
        {
            try
            {
                Updater.Poll();
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Updater stopped: {e}");
                enabled = false;
            }
        }
    }
}
