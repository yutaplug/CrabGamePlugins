using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace AlwaysRun
{
    // The "Always Run" checkbox in Settings > Controls, made by copying the "hold crouch" one.
    internal static class SettingsOption
    {
        const string RowName = "AlwaysRun";

        internal static void Add(object settings)
        {
            var original = (Component)settings.GetType().GetProperty("holdCrouch").GetValue(settings);
            Transform row = original.transform;
            if (row.parent.Find(RowName) != null)
                return;

            GameObject copy = UnityEngine.Object.Instantiate(row.gameObject, row.parent);
            copy.name = RowName;
            copy.transform.SetSiblingIndex(row.GetSiblingIndex() + 1);
            copy.GetComponentInChildren<TextMeshProUGUI>(true).text = "Always Run";

            // The checkbox class is obfuscated, so it is used through its member names.
            Type type = original.GetType();
            object checkbox = Activator.CreateInstance(type, copy.GetComponent(original.GetIl2CppType()).Pointer);
            type.GetMethod("SetSetting", new[] { typeof(bool) }).Invoke(checkbox, new object[] { Plugin.Enabled.Value });

            var changed = (UnityEvent)type.GetProperty("m_OnClick").GetValue(checkbox);
            changed.AddListener((Action)(() =>
            {
                Plugin.Enabled.Value = (int)type.GetProperty("currentSetting").GetValue(checkbox) == 1;
                Plugin.Instance.Log.LogInfo($"Always run is {(Plugin.Enabled.Value ? "on" : "off")}");
            }));

            Plugin.Instance.Log.LogInfo("Added the option to the controls settings");
        }
    }
}
