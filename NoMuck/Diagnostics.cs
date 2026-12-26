using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using UnhollowerRuntimeLib.XrefScans;

namespace NoMuck
{
    // Logs what the chat methods call and which string literals they use, so the
    // actual censoring path can be confirmed from BepInEx/LogOutput.log.
    internal static class Diagnostics
    {
        internal static void LogChatXrefs()
        {
            if (NoMuck.ChatBoxType != null)
            {
                Dump(AccessTools.DeclaredMethod(NoMuck.ChatBoxType, "AppendMessage"));
                Dump(AccessTools.DeclaredMethod(NoMuck.ChatBoxType, "SendMessage"));
                foreach (MethodInfo method in AccessTools.GetDeclaredMethods(NoMuck.ChatBoxType)
                    .Where(m => m.ReturnType == typeof(string) && !m.Name.Contains("_PDM_") && !m.Name.StartsWith("get_")))
                    Dump(method);
            }

            if (NoMuck.ProfanityFilterType != null)
                Dump(AccessTools.DeclaredMethod(NoMuck.ProfanityFilterType, "ProfanityFilterString"));
        }

        static void Dump(MethodBase method)
        {
            if (method == null)
                return;

            var log = NoMuck.Instance.Log;
            log.LogInfo($"[xref] {method.DeclaringType.Name}.{method.Name}");
            try
            {
                foreach (XrefInstance xref in XrefScanner.XrefScan(method))
                {
                    if (xref.Type == XrefType.Global)
                    {
                        string literal = xref.ReadAsObject()?.ToString();
                        if (literal != null)
                            log.LogInfo($"[xref]    string \"{literal}\"");
                    }
                    else
                    {
                        MethodBase callee = xref.TryResolve();
                        if (callee != null)
                            log.LogInfo($"[xref]    calls {callee.DeclaringType?.Name}.{callee.Name}");
                    }
                }
            }
            catch (Exception e)
            {
                log.LogWarning($"[xref]    scan failed: {e.Message}");
            }
        }
    }
}
