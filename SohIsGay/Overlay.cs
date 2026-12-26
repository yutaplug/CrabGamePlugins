using System;
using System.Collections.Generic;
using TMPro;
using UnhollowerBaseLib;
using UnhollowerRuntimeLib;
using UnityEngine;
using UnityEngine.UI;

namespace SohIsGay
{
    // Fills the screen with rows of text, leaving gaps where the buttons are.
    internal static class Overlay
    {
        const float ButtonPadding = 14f;

        // Anything covering this much of the screen is a backdrop, not a button.
        const float BackdropFraction = 0.6f;

        static readonly List<TextMeshProUGUI> labels = new();
        static readonly List<Rect> buttons = new();
        static readonly List<Vector2> blocked = new();
        static readonly Il2CppStructArray<Vector3> corners = new(4);

        static GameObject root;
        static Vector2 labelSize;

        internal static void Refresh()
        {
            if (!StartMenu.IsOpen())
            {
                if (root != null)
                    root.SetActive(false);
                return;
            }

            // The overlay lives in the menu scene, so it has to be rebuilt every time that scene loads.
            if (root == null)
                Create();
            root.SetActive(true);

            FindButtons();
            Layout();
        }

        static void Create()
        {
            // Borrow the menu's own font.
            var existing = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<TextMeshProUGUI>(), false);
            TMP_FontAsset font = existing.Length > 0 ? existing[0].Cast<TextMeshProUGUI>().font : null;

            // No GraphicRaycaster is added, so the text can never swallow clicks.
            root = new GameObject("SohIsGay");
            Canvas canvas = root.AddComponent(Il2CppType.Of<Canvas>()).Cast<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;

            labels.Clear();
            TextMeshProUGUI first = AddLabel(font);
            labelSize = new Vector2(first.preferredWidth + Plugin.FontSize.Value * 0.8f, Plugin.FontSize.Value * 1.4f);
            Plugin.Instance.Log.LogInfo($"Start menu overlay created, label size {labelSize.x:0}x{labelSize.y:0}");
        }

        static TextMeshProUGUI AddLabel(TMP_FontAsset font)
        {
            var holder = new GameObject("Text");
            holder.transform.SetParent(root.transform, false);

            TextMeshProUGUI label = holder.AddComponent(Il2CppType.Of<TextMeshProUGUI>()).Cast<TextMeshProUGUI>();
            if (font != null)
                label.font = font;
            label.text = Plugin.Text.Value;
            label.fontSize = Plugin.FontSize.Value;
            label.enableWordWrapping = false;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;

            // Anchored to the bottom left, so positions are plain screen pixels.
            RectTransform rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;

            labels.Add(label);
            return label;
        }

        // Screen rectangles of everything clickable: buttons, input fields, sliders, dropdowns.
        static void FindButtons()
        {
            buttons.Clear();
            foreach (UnityEngine.Object found in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Selectable>(), false))
            {
                Component selectable = found.Cast<Component>();
                RectTransform rect = selectable.transform.TryCast<RectTransform>();
                Component parent = selectable.GetComponentInParent(Il2CppType.Of<Canvas>());
                if (rect == null || parent == null)
                    continue;

                Canvas canvas = parent.Cast<Canvas>().rootCanvas;
                Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

                rect.GetWorldCorners(corners);
                Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
                Vector2 max = min;
                for (int i = 1; i < 4; i++)
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
                    min = new Vector2(Math.Min(min.x, point.x), Math.Min(min.y, point.y));
                    max = new Vector2(Math.Max(max.x, point.x), Math.Max(max.y, point.y));
                }

                if ((max.x - min.x) * (max.y - min.y) > Screen.width * Screen.height * BackdropFraction)
                    continue;

                buttons.Add(Rect.MinMaxRect(min.x - ButtonPadding, min.y - ButtonPadding, max.x + ButtonPadding, max.y + ButtonPadding));
            }
        }

        static void Layout()
        {
            int used = 0;
            int rows = Math.Max(1, (int)(Screen.height / labelSize.y));
            float rowHeight = (float)Screen.height / rows;

            for (int row = 0; row < rows; row++)
            {
                float bottom = row * rowHeight;
                float top = bottom + rowHeight;

                blocked.Clear();
                foreach (Rect button in buttons)
                    if (button.yMin < top && button.yMax > bottom)
                        blocked.Add(new Vector2(button.xMin, button.xMax));
                blocked.Sort((a, b) => a.x.CompareTo(b.x));

                // Walk left to right, filling each free stretch between buttons.
                float from = 0f;
                foreach (Vector2 span in blocked)
                {
                    used = Fill(from, Math.Min(span.x, Screen.width), bottom + rowHeight / 2f, used);
                    from = Math.Max(from, span.y);
                }
                used = Fill(from, Screen.width, bottom + rowHeight / 2f, used);
            }

            for (int i = used; i < labels.Count; i++)
                labels[i].gameObject.SetActive(false);
        }

        static int Fill(float from, float to, float y, int used)
        {
            int count = (int)((to - from) / labelSize.x);
            for (int i = 0; i < count; i++)
            {
                TextMeshProUGUI label = used < labels.Count ? labels[used] : AddLabel(labels[0].font);
                label.gameObject.SetActive(true);
                label.rectTransform.anchoredPosition = new Vector2(from + (to - from) * (i + 0.5f) / count, y);
                used++;
            }
            return used;
        }
    }
}
