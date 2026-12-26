using System;
using UnityEngine;

namespace SohIsGay
{
    // Drives the overlay. Kept minimal because this class is injected into IL2CPP.
    public sealed class Ticker : MonoBehaviour
    {
        const float Interval = 0.2f;

        float next;

        public Ticker(IntPtr pointer) : base(pointer) { }

        void Update()
        {
            if (Time.unscaledTime < next)
                return;
            next = Time.unscaledTime + Interval;

            try
            {
                Overlay.Refresh();
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"Overlay stopped: {e}");
                enabled = false;
            }
        }
    }
}
