using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SohIsGay
{
    // The game's menu manager. Its class name is obfuscated and can change between game
    // updates, so it is located by its field names, which survived obfuscation.
    internal static class StartMenu
    {
        static PropertyInfo instance;
        static PropertyInfo menuUi;

        internal static bool Find()
        {
            const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            Type type = typeof(CurrentSettings).Assembly.GetTypes()
                .FirstOrDefault(t => t.GetProperty("menuUi", declared) != null && t.GetProperty("lobbyUi", declared) != null);

            instance = type?.GetProperty("Instance", declared);
            menuUi = type?.GetProperty("menuUi", declared);
            return instance != null && menuUi != null;
        }

        // True only on the start screen itself, not in the lobby or in a match.
        internal static bool IsOpen()
        {
            // "is null" would miss objects Unity has already destroyed, hence the casts and ==.
            var manager = (UnityEngine.Object)instance.GetValue(null);
            if (manager == null)
                return false;

            var panel = (GameObject)menuUi.GetValue(manager);
            return panel != null && panel.activeInHierarchy;
        }
    }
}
