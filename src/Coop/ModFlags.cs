using System;

namespace Mods.BattletechUCU.Coop
{
    /// <summary>
    /// On/off flags kept in the AppDomain (a plain bool, a type every DLL shares). A flag nobody set is off.
    /// (Was Shared's, for SkirmishCoop; co-op only since the co-op mods merged into SeamlessCoop, 2026-12-11.)
    /// </summary>
    public static class ModFlags
    {
        /// <summary>Skirmish co-op (SeamlessCoop's SkirmishCoop setting): a skirmish the host starts while hosting is a co-op battle.</summary>
        public const string SkirmishCoop = "BattletechUCU.Flag.SkirmishCoop";

        public static void Set(string flag) { try { AppDomain.CurrentDomain.SetData(flag, true); } catch { } }

        public static bool On(string flag)
        {
            try { return AppDomain.CurrentDomain.GetData(flag) is bool b && b; }
            catch { return false; }
        }
    }
}
