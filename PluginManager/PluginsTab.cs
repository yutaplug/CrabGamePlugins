using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnhollowerBaseLib;
using UnhollowerRuntimeLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PluginManager
{
    // The "Plugins" tab in the settings, made from copies of the game's own tab button, page and checkbox.
    internal static class PluginsTab
    {
        const string PageName = "Plugins";

        // The tab bar is 840 wide. The game's five tabs are 150 each, so six only fit when narrower.
        const float TabWidth = 140;

        // Update the texts of one row. They return false once the menu is gone, which happens on every scene change.
        static readonly List<Func<bool>> rows = new();

        internal static void Add(object settings)
        {
            Transform root = ((Component)settings).transform;
            if (root.Find(PageName) != null)
                return;

            // Settings/Controls/Container/Content/<row>
            Transform row = ((Component)settings.GetType().GetProperty("holdCrouch").GetValue(settings)).transform;
            Transform controls = row.parent.parent.parent;
            Transform keyRow = ((Component)settings.GetType().GetProperty("forward").GetValue(settings)).transform;

            object tabs = As(Plugin.TabsType, root.GetComponentInChildren(Il2CppType.From(Plugin.TabsType), true));
            var pagesProperty = Plugin.TabsType.GetProperty("settingMenus");
            var buttonsProperty = Plugin.TabsType.GetProperty("btns");
            var pages = (Il2CppReferenceArray<GameObject>)pagesProperty.GetValue(tabs);
            var buttons = (Il2CppReferenceArray<RawImage>)buttonsProperty.GetValue(tabs);

            GameObject page = CreatePage(controls, row, keyRow);
            RawImage button = CreateButton(buttons[buttons.Length - 1], () => Plugin.TabsType.GetMethod("Select").Invoke(tabs, new object[] { pages.Length }));

            pagesProperty.SetValue(tabs, Append(pages, page));
            buttonsProperty.SetValue(tabs, Append(buttons, button));

            foreach (RawImage tab in (Il2CppReferenceArray<RawImage>)buttonsProperty.GetValue(tabs))
            {
                RectTransform rect = tab.rectTransform;
                rect.sizeDelta = new Vector2(TabWidth, rect.sizeDelta.y);
            }

            Plugin.Instance.Log.LogInfo($"Added the Plugins tab with {PluginFile.All.Count - 1} plugins");
        }

        static GameObject CreatePage(Transform original, Transform row, Transform keyRow)
        {
            GameObject page = UnityEngine.Object.Instantiate(original.gameObject, original.parent);
            page.name = PageName;
            page.SetActive(false);

            Transform content = page.transform.Find("Container/Content");
            for (int i = 0; i < content.childCount; i++)
            {
                // Destroying takes until the end of the frame, so hide them from the layout too.
                GameObject child = content.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }

            AddUpdateRow(keyRow, content);
            foreach (PluginFile plugin in PluginFile.All.Where(p => !p.IsSelf))
                AddRow(row, content, plugin);
            Refresh();
            return page;
        }

        // Called when the updater has news, and after a plugin was turned on or off.
        internal static void Refresh() => rows.RemoveAll(update => !update());

        // A copy of a key binding row, which has a text on the left and a button on the right.
        static void AddUpdateRow(Transform original, Transform content)
        {
            GameObject row = UnityEngine.Object.Instantiate(original.gameObject, content);
            row.name = "Updates";
            row.SetActive(true);

            // Without its script, the row no longer has anything to do with key bindings.
            Type type = Plugin.SettingsStart.DeclaringType.GetProperty("forward").PropertyType;
            UnityEngine.Object.Destroy(row.GetComponent(Il2CppType.From(type)));

            Button button = row.GetComponentInChildren<Button>(true);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener((Action)(() =>
            {
                if (Updater.Busy)
                    return;
                if (Updater.Available.Count > 0)
                    Updater.UpdateAll();
                else
                    Updater.Check();
            }));

            TextMeshProUGUI label = row.transform.Find("Text").gameObject.GetComponentInChildren<TextMeshProUGUI>(true);
            TextMeshProUGUI buttonText = button.gameObject.GetComponentInChildren<TextMeshProUGUI>(true);
            FitText(label);
            PluginFile self = PluginFile.All.First(p => p.IsSelf);
            rows.Add(() =>
            {
                if (label == null)
                    return false;
                label.text = $"{Updater.Status} (PluginManager {self.Version})";
                buttonText.text = Updater.Available.Count > 0 ? "Update all" : "Check for updates";
                button.gameObject.SetActive(!Updater.Busy && (Updater.Available.Count > 0 || !PluginFile.All.Any(p => p.Updated)));
                return true;
            });
        }

        // Shrinks texts that are longer than the row allows.
        static void FitText(TextMeshProUGUI text)
        {
            text.enableWordWrapping = false;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 10f;
            text.enableAutoSizing = true;
        }

        static void AddRow(Transform original, Transform content, PluginFile plugin)
        {
            GameObject row = UnityEngine.Object.Instantiate(original.gameObject, content);
            row.name = plugin.Name;
            row.SetActive(true);

            TextMeshProUGUI label = row.GetComponentInChildren<TextMeshProUGUI>(true);
            FitText(label);
            rows.Add(() =>
            {
                if (label == null)
                    return false;
                string note = plugin.NeedsRestart ? " (after restart)" : plugin.HasUpdate ? $" ({plugin.Latest} available)" : "";
                label.text = $"{plugin.Name} {plugin.Version}{note}";
                return true;
            });

            // The checkbox class is obfuscated, so it is used through its member names.
            Type type = Plugin.SettingsStart.DeclaringType.GetProperty("holdCrouch").PropertyType;
            object checkbox = As(type, row.GetComponent(Il2CppType.From(type)));
            void SetChecked(bool value) => type.GetMethod("SetSetting", new[] { typeof(bool) }).Invoke(checkbox, new object[] { value });
            SetChecked(plugin.Enabled);

            ((UnityEvent)type.GetProperty("m_OnClick").GetValue(checkbox)).AddListener((Action)(() =>
            {
                bool enable = (int)type.GetProperty("currentSetting").GetValue(checkbox) == 1;
                if (enable == plugin.Enabled)
                    return;

                try
                {
                    plugin.SetEnabled(enable);
                    Plugin.Instance.Log.LogInfo($"{plugin.Name} will be {(enable ? "enabled" : "disabled")} on the next start");
                }
                catch (Exception e)
                {
                    Plugin.Instance.Log.LogError($"Could not {(enable ? "enable" : "disable")} {plugin.Name}: {e.Message}");
                    SetChecked(plugin.Enabled);
                }
                Refresh();
            }));
        }

        static RawImage CreateButton(RawImage original, Action select)
        {
            GameObject copy = UnityEngine.Object.Instantiate(original.gameObject, original.transform.parent);
            copy.name = PageName;
            copy.GetComponentInChildren<TextMeshProUGUI>(true).text = PageName;

            // The copied button would still open the original's page.
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(select);
            return copy.GetComponent<RawImage>();
        }

        static object As(Type type, Component component) => Activator.CreateInstance(type, component.Pointer);

        static Il2CppReferenceArray<T> Append<T>(Il2CppReferenceArray<T> array, T item) where T : Il2CppObjectBase
        {
            var result = new Il2CppReferenceArray<T>(array.Length + 1);
            for (int i = 0; i < array.Length; i++)
                result[i] = array[i];
            result[array.Length] = item;
            return result;
        }
    }
}
