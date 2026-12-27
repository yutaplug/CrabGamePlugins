using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CopyProfileLink
{
    // The button in the manage player window, made by copying the "Mute" one.
    internal static class CopyButton
    {
        const string Name = "CopyProfileLink";
        const string Text = "Copy Steam profile link";

        // Height of a button plus the space between two.
        const float RowHeight = 37f;

        static TextMeshProUGUI label;

        internal static void Add(object manager)
        {
            var window = ((Transform)Plugin.WindowType.GetProperty("window").GetValue(manager)).Cast<RectTransform>();
            Transform original = ((TextMeshProUGUI)Plugin.WindowType.GetProperty("muteText").GetValue(manager)).transform.parent;
            if (original.parent.Find(Name) != null)
                return;

            // A layout group puts the copy below the other buttons.
            GameObject copy = UnityEngine.Object.Instantiate(original.gameObject, original.parent);
            copy.name = Name;

            // The window has a fixed height. It closes when you click outside it, so it has to cover the button.
            window.sizeDelta += new Vector2(0f, RowHeight);

            // The copied button would still mute the player.
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener((Action)(() => Copy((ulong)Plugin.SteamId.GetValue(manager))));

            label = copy.GetComponentInChildren<TextMeshProUGUI>(true);
            FitText(label);
            ResetText();
            Plugin.Instance.Log.LogInfo("Added the button to the manage player window");
        }

        // The text is much longer than "Mute", so shrink it to the size of the button.
        static void FitText(TextMeshProUGUI text)
        {
            ContentSizeFitter fitter = text.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                fitter.enabled = false;

            text.rectTransform.sizeDelta = new Vector2(-8f, -6f);
            text.enableWordWrapping = false;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 8f;
            text.enableAutoSizing = true;
        }

        static void Copy(ulong steamId)
        {
            GUIUtility.systemCopyBuffer = $"https://steamcommunity.com/profiles/{steamId}";
            label.text = "Copied!";
        }

        // Called whenever the window opens or closes.
        internal static void ResetText()
        {
            if (label != null)
                label.text = Text;
        }
    }
}
