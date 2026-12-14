using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// Unity objects by reflection. The mod builds without Unity's own assemblies (and without UCU's BattleTech.Common),
    /// so anything typed by them (GameObject, Transform, UnityEvent, GameServerConfiguration, ...) is reached by name.
    /// </summary>
    internal static class Unity
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        internal static object Get(object o, string name)
        {
            if (o == null) return null;
            Type t = o.GetType();
            PropertyInfo p = AccessTools.Property(t, name);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = AccessTools.Field(t, name);
            if (f != null) return f.GetValue(o);
            throw new MissingMemberException(t.FullName, name);
        }

        /// <summary>Calls an instance method, picking the overload whose parameter count matches and whose types accept the arguments.</summary>
        internal static object Call(object o, string name, params object[] args)
        {
            MethodInfo m = Find(o.GetType(), name, args, instance: true) ?? throw new MissingMethodException(o.GetType().FullName, name);
            return m.Invoke(o, args);
        }

        internal static object CallStatic(Type t, string name, params object[] args)
        {
            MethodInfo m = Find(t, name, args, instance: false) ?? throw new MissingMethodException(t?.FullName, name);
            return m.Invoke(null, args);
        }

        static MethodInfo Find(Type t, string name, object[] args, bool instance)
        {
            for (; t != null; t = t.BaseType)
                foreach (MethodInfo m in t.GetMethods(Any | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != name || m.IsGenericMethodDefinition || m.IsStatic == instance) continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length != args.Length) continue;
                    bool ok = true;
                    for (int i = 0; i < ps.Length && ok; i++)
                        ok = args[i] == null ? !ps[i].ParameterType.IsValueType : ps[i].ParameterType.IsInstanceOfType(args[i]);
                    if (ok) return m;
                }
            return null;
        }

        /// <summary>UnityEngine.Object.Instantiate(original, parent).</summary>
        internal static object Instantiate(object original, object parent)
        {
            Type obj = original.GetType();
            while (obj != null && obj.FullName != "UnityEngine.Object") obj = obj.BaseType;
            return CallStatic(obj, "Instantiate", original, parent);
        }

        static readonly System.Reflection.PropertyInfo CurtainVisible = HarmonyLib.AccessTools.Property(HarmonyLib.AccessTools.TypeByName("BattleTech.UI.LoadingCurtain"), "IsVisible");

        /// <summary>The game's loading screen is up (LoadingCurtain.IsVisible, a Unity type: by name).</summary>
        internal static bool LoadingCurtainUp()
        {
            try { return CurtainVisible != null && (bool)CurtainVisible.GetValue(null, null); }
            catch (System.Reflection.TargetInvocationException e) { Log.ErrorOnce("could not read the loading screen's state; PLAYERS treats it as down", e.InnerException); return false; }
        }

    }
}
