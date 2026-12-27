using TMPro;
using UnhollowerRuntimeLib;
using UnityEngine;

namespace FpsCounter
{
    // The number in the top left corner.
    internal static class Overlay
    {
        const float Margin = 10f;
        const float ShadowOffset = 2f;

        static TextMeshProUGUI shadow;
        static TextMeshProUGUI label;

        internal static void Show(int fps, Transform parent)
        {
            if (label == null && !Create(parent))
                return;

            string text = $"{fps} FPS";
            shadow.text = text;
            label.text = text;
        }

        // False while the game has no text on screen yet to take the font from.
        static bool Create(Transform parent)
        {
            var existing = Object.FindObjectsOfType(Il2CppType.Of<TextMeshProUGUI>(), false);
            if (existing.Length == 0)
                return false;
            TMP_FontAsset font = existing[0].Cast<TextMeshProUGUI>().font;

            // Destroyed when the scene changes, after which Show creates it again.
            // No GraphicRaycaster is added, so the text can never swallow clicks.
            var root = new GameObject("FpsCounter");
            root.transform.SetParent(parent, false);
            Canvas canvas = root.AddComponent(Il2CppType.Of<Canvas>()).Cast<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30001;

            // The dark copy behind the text keeps it readable on bright maps.
            shadow = AddLabel(root.transform, font, Color.black, ShadowOffset);
            label = AddLabel(root.transform, font, Color.white, 0f);
            Plugin.Instance.Log.LogInfo("FPS counter created");
            return true;
        }

        static TextMeshProUGUI AddLabel(Transform parent, TMP_FontAsset font, Color color, float offset)
        {
            var holder = new GameObject("Text");
            holder.transform.SetParent(parent, false);

            TextMeshProUGUI text = holder.AddComponent(Il2CppType.Of<TextMeshProUGUI>()).Cast<TextMeshProUGUI>();
            if (font != null)
                text.font = font;
            text.fontSize = Plugin.FontSize.Value;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = color;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            var topLeft = new Vector2(0f, 1f);
            rect.anchorMin = topLeft;
            rect.anchorMax = topLeft;
            rect.pivot = topLeft;
            rect.anchoredPosition = new Vector2(Margin + offset, -Margin - offset);
            return text;
        }
    }
}
