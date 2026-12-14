using System.Collections.Generic;
using BattleTech.Network;
using BattleTech.Network.Server;
using BattleTech.Network.Server.Sessions;
using HarmonyLib;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>UCU's private CampaignSessionHost fields the session code reads: the mission setup and the connected clients.</summary>
    internal static class HostRefs
    {
        internal static readonly AccessTools.FieldRef<CampaignSessionHost, CampaignSetupState> SetupRef =
            AccessTools.FieldRefAccess<CampaignSessionHost, CampaignSetupState>("setup");
        static readonly AccessTools.FieldRef<CampaignSessionHost, List<NetworkSession>> ClientsRef =
            AccessTools.FieldRefAccess<CampaignSessionHost, List<NetworkSession>>("clients");

        internal static int ClientCount(CampaignSessionHost host) => ClientsRef(host)?.Count ?? 0;

        internal static List<NetworkSession> Clients(CampaignSessionHost host) => ClientsRef(host) ?? new List<NetworkSession>();
    }
}
