using System;
using System.Reflection;

namespace NewTagMod
{
    // The camera flight at the start of a round, with the panel that explains the mode.
    internal static class Intro
    {
        static MethodInfo invokeStop;
        static bool failed;

        internal static MethodInfo Update { get; private set; }

        internal static bool Find()
        {
            Type type = Game.With("Instance", "InvokeStop", "Update");
            invokeStop = type?.GetMethod("InvokeStop", Game.Declared);
            Update = type?.GetMethod("Update", Game.Declared);
            return Update != null;
        }

        // Does the same as the Continue button. Returns whether it was skipped.
        internal static bool Skip(object intro)
        {
            if (failed || !Settings.Enabled || !Settings.SkipIntro)
                return false;

            try
            {
                invokeStop.Invoke(intro, null);
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Instance.Log.LogError($"Could not skip the intro: {e}");
                return false;
            }
        }
    }
}
