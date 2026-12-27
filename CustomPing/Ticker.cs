using System;
using UnityEngine;

namespace CustomPing
{
    // Notices when typing in the ping field ends. Kept minimal because this class is injected into IL2CPP.
    public sealed class Ticker : MonoBehaviour
    {
        public Ticker(IntPtr pointer) : base(pointer) { }

        void Update()
        {
            try
            {
                PingField.Poll();
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Ping field stopped: {e}");
                enabled = false;
            }
        }
    }
}
