using System;
using UnityEngine;

namespace FpsCounter
{
    // Counts frames. Kept minimal because this class is injected into IL2CPP.
    public sealed class Ticker : MonoBehaviour
    {
        const float Interval = 0.5f;

        int frames;
        float start;

        public Ticker(IntPtr pointer) : base(pointer) { }

        void Update()
        {
            frames++;
            float elapsed = Time.unscaledTime - start;
            if (elapsed < Interval)
                return;

            try
            {
                Overlay.Show((int)Math.Round(frames / elapsed), transform);
            }
            catch (Exception e)
            {
                Plugin.Instance.Log.LogError($"FPS counter stopped: {e}");
                enabled = false;
            }

            frames = 0;
            start = Time.unscaledTime;
        }
    }
}
