using System;
using System.Linq;
using System.Reflection;

namespace NewTagMod
{
    // Access to the game's classes. Their names are obfuscated and can change between game
    // updates, so they are located by member names, which survived obfuscation.
    internal static class Game
    {
        internal const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        static readonly Type[] types = typeof(CurrentSettings).Assembly.GetTypes();

        internal static Type With(params string[] members) => types.FirstOrDefault(t => members.All(m => t.GetMember(m, Declared).Length > 0));

        internal static object Instance(Type type) => type.GetProperty("Instance").GetValue(null);

        internal static object Get(object instance, string property) => instance.GetType().GetProperty(property).GetValue(instance);
    }
}
