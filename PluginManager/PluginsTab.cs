using System;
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

        internal static void Add(object settings)
        {
            Transform root = ((Component)settings).transform;
            if (root.Find(PageName) != null)
                return;

            // Settings/Controls/Container/Content/<row>
            Transform row = ((Component)settings.GetType().GetProperty("holdCrouch").GetValue(settings)).transform;
            Transform controls = row.parent.parent.parent;

            object tabs = As(Plugin.TabsType, root.GetComponentInChildren(Il2CppType.From(Plugin.TabsType), true));
            var pagesProperty = Plugin.TabsType.GetProperty("settingMenus");
            var buttonsProperty = Plugin.TabsType.GetProperty("btns");
            var pages = (Il2CppReferenceArray<GameObject>)pagesProperty.GetValue(tabs);
            var buttons = (Il2CppReferenceArray<RawImage>)buttonsProperty.GetValue(tabs);

            GameObject page = CreatePage(controls, row);
            RawImage button = CreateButton(buttons[buttons.Length - 1], () => Plugin.TabsType.GetMethod("Select").Invoke(tabs, new object[] { pages.Length }));

            pagesProperty.SetValue(tabs, Append(pages, page));
            buttonsProperty.SetValue(tabs, Append(buttons, button));

            foreach (RawImage tab in (Il2CppReferenceArray<RawImage>)buttonsProperty.GetValue(tabs))
            {
                RectTransform rect = tab.rectTransform;
                rect.sizeDelta = new Vector2(TabWidth, rect.sizeDelta.y);
            }

            Plugin.Instance.Log.LogInfo($"Added the Plugins tab with {PluginFile.All.Count} plugins");
        }

        static GameObject CreatePage(Transform original, Transform row)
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

            foreach (PluginFile plugin in PluginFile.All)
                AddRow(row, content, plugin);
            return page;
        }

        static void AddRow(Transform original, Transform content, PluginFile plugin)
        {
            GameObject row = UnityEngine.Object.Instantiate(original.gameObject, content);
            row.name = plugin.Name;
            row.SetActive(true);

            TextMeshProUGUI label = row.GetComponentInChildren<TextMeshProUGUI>(true);
            void UpdateLabel() => label.text = plugin.NeedsRestart ? $"{plugin.Name} (after restart)" : plugin.Name;
            UpdateLabel();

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
                UpdateLabel();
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
