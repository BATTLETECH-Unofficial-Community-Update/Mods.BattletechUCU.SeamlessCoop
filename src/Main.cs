using Mods.BattletechUCU.Coop;

namespace Mods.BattletechUCU.SeamlessCoop
{
    /// <summary>
    /// ModTek entry point (mod.json DLLEntryPoint). Campaign, Career and Skirmish co-op, each switched by its setting
    /// (CampaignCoop, CareerCoop, SkirmishCoop in mod.json, or COOP > OPTIONS > MODES). The co-op itself is BattletechUCU
    /// Shared's core (src\Coop in Shared, compiled into this DLL).
    /// </summary>
    public static class Main
    {
        public static void Init(string modDirectory, string settingsJson) =>
            CoopCore.Start("Mods.BattletechUCU.SeamlessCoop", modDirectory, settingsJson);
    }
}
