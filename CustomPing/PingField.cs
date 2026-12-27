using TMPro;
using UnhollowerRuntimeLib;
using UnityEngine;
using UnityEngine.UI;

namespace CustomPing
{
    // The text field for the custom ping, in the bar at the top of the player list (Tab).
    // Empty means off.
    internal static class PingField
    {
        const string Name = "CustomPing";
        const float FontSize = 28f;

        // The bar is 940 wide, and the game uses the first 282.
        const float Width = 300f;
        const float LabelWidth = 190f;
        const float Margin = 5f;

        static object playerList;
        static TMP_InputField input;
        static bool wasFocused;
        static bool tabReleased;
        static int lastFocused = -1;

        // Also true in the frame after typing, because the Enter or Escape that ended it is still pressed then.
        internal static bool IsTyping
        {
            get
            {
                if (input != null && input.isFocused)
                    lastFocused = Time.frameCount;
                return lastFocused >= 0 && Time.frameCount - lastFocused <= 1;
            }
        }

        internal static void Add(object list)
        {
            var window = (GameObject)Plugin.PlayerListType.GetProperty("parent").GetValue(list);
            Transform bar = window.transform.Find("Header/Tabs");
            if (bar.Find(Name) != null)
                return;

            // A copy of the "Players" tab. A layout group puts it after the number of players.
            // It stays inactive until it is finished, because the text field sets itself up when it becomes active.
            GameObject box = Object.Instantiate(bar.Find("TabUI").gameObject, bar);
            box.SetActive(false);
            box.name = Name;
            RectTransform rect = box.transform.Cast<RectTransform>();
            rect.sizeDelta = new Vector2(Width, rect.sizeDelta.y);

            TextMeshProUGUI label = box.GetComponentInChildren<TextMeshProUGUI>(true);
            label.enableAutoSizing = false;
            label.enableWordWrapping = false;
            label.fontSize = FontSize;

            var holder = new GameObject("Field");
            RectTransform area = holder.AddComponent(Il2CppType.Of<RectTransform>()).Cast<RectTransform>();
            area.SetParent(box.transform, false);
            Place(area, LabelWidth + Margin, Width - LabelWidth - 2 * Margin);

            TextMeshProUGUI number = CopyText(label, area, "");
            TextMeshProUGUI off = CopyText(label, area, "off");

            label.text = "Custom ping:";
            label.alignment = TextAlignmentOptions.MidlineRight;
            Place(label.rectTransform, Margin, LabelWidth - Margin);

            input = holder.AddComponent(Il2CppType.Of<TMP_InputField>()).Cast<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = number;
            input.placeholder = off;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.characterLimit = 6;

            // The copied button would still open the player list. Clicking the label selects the field instead.
            Button button = box.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            TMP_InputField target = input;
            button.onClick.AddListener((System.Action)(() => target.ActivateInputField()));

            playerList = list;
            wasFocused = false;
            tabReleased = false;
            Refresh();
            box.SetActive(true);
            Plugin.Instance.Log.LogInfo("Added the ping field to the player list");
        }

        static TextMeshProUGUI CopyText(TextMeshProUGUI original, Transform parent, string content)
        {
            TextMeshProUGUI text = Object.Instantiate(original.gameObject, parent).GetComponent<TextMeshProUGUI>();
            text.text = content;
            text.alignment = TextAlignmentOptions.MidlineLeft;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            return text;
        }

        // As high as the box, at a fixed distance from its left side.
        static void Place(RectTransform rect, float x, float width)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, 0f);
        }

        // Also called when the list is updated, because the config file can be edited while the game runs.
        internal static void Refresh()
        {
            if (input != null && !input.isFocused)
                input.SetTextWithoutNotify(Settings.Enabled ? Settings.Ping.ToString() : "");
        }

        // The list closes when Tab is released. That is ignored while typing, so it has to happen afterwards.
        internal static void TabReleased() => tabReleased = true;

        // Called every frame.
        internal static void Poll()
        {
            if (input == null)
                return;

            bool focused = input.isFocused;
            if (wasFocused && !focused)
                Save();
            wasFocused = focused;

            if (tabReleased && !IsTyping)
            {
                tabReleased = false;
                Plugin.PlayerListType.GetMethod("Toggle", new[] { typeof(bool) }).Invoke(playerList, new object[] { false });
            }
        }

        static void Save()
        {
            Settings.ReloadIfChanged();
            if (int.TryParse(input.text, out int ping))
            {
                Settings.Ping = ping;
                Settings.Enabled = true;
            }
            else if (string.IsNullOrEmpty(input.text))
                Settings.Enabled = false;

            Refresh();
            Plugin.Instance.Log.LogInfo($"Custom ping changed - {Settings.Describe()}");
        }
    }
}
