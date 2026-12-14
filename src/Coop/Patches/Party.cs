using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleTech.Network;
using BattleTech.Network.Server;
using BattleTech.Network.Server.Sessions;
using HarmonyLib;
using UnityEngine;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>
    /// The party: who the host plays with, independent of the save that is loaded (Sam, 2026-12-13: "make getting people
    /// into your session a standalone event that carries through with whatever you're doing ... we still want to respect
    /// permission grants, even if this moves those permission grants up to outside the actual save load").
    ///
    /// A party forms when a friend waits in the main-menu lobby or connects; from then on, for the rest of this game run,
    /// loading a save, starting a contract or loading a battle save hosts by itself (AutoHost, HostedBattlePatch,
    /// AnyBattleSavePatch). A player who never forms one never hosts, so nothing changes for single-player play.
    ///
    /// Grants live with the party. Each grant the host gives in UCU's MULTIPLAYER panel (CampaignSessionHost.SetPermissions,
    /// which also writes UCU's per-campaign file) is written here too, by UCU player id; when that player connects in any
    /// campaign, that grant is applied through the same SetPermissions. A player the host never admitted has no entry and
    /// keeps UCU's default (no permissions). An entry also means the host admitted that player once, so their later join
    /// requests are accepted without asking (Known); anyone new goes through UCU's own join approval.
    /// The file is the host's, outside the mod folder so an update keeps it: persistentDataPath\SeamlessCoop\party.tsv
    /// (player id, flags, handle per line).
    /// </summary>
    internal static class Party
    {
        static bool _hadGuest;
        static Dictionary<string, (int flags, string handle)> _grants;

        /// <summary>A friend waits in the main-menu lobby, or one has connected during this game run.</summary>
        internal static bool Formed => _hadGuest || WaitingRoom.Waiting.Count > 0;

        internal static void GuestConnected() => _hadGuest = true;

        static string FilePath => Path.Combine(Application.persistentDataPath, "SeamlessCoop", "party.tsv");

        static Dictionary<string, (int flags, string handle)> Grants
        {
            get
            {
                if (_grants != null) return _grants;
                _grants = new Dictionary<string, (int, string)>(StringComparer.Ordinal);
                try
                {
                    if (File.Exists(FilePath))
                        foreach (string line in File.ReadAllLines(FilePath))
                        {
                            string[] f = line.Split('\t');
                            if (f.Length >= 2 && f[0].Length > 0 && int.TryParse(f[1], out int flags)) _grants[f[0]] = (flags, f.Length > 2 ? f[2] : "");
                        }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Log.Error("could not read the party's grants (" + FilePath + "); players start with UCU's defaults", e);
                }
                return _grants;
            }
        }

        /// <summary>The host admitted this player before (UCU "always allow", or a party entry).</summary>
        internal static bool Known(CampaignSessionHost host, string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return false;
            if (Grants.ContainsKey(playerId)) return true;
            CampaignSidecar sidecar = host == null ? null : Player2Seat.SidecarRef(host);
            return sidecar != null && sidecar.AlwaysAllow(playerId);
        }

        internal static bool TryGrant(string playerId, out CampaignPermission flags)
        {
            bool found = Grants.TryGetValue(playerId ?? "", out var g);
            flags = found ? (CampaignPermission)g.flags : CampaignPermission.None;
            return found;
        }

        internal static void Record(string playerId, CampaignPermission flags, string handle)
        {
            if (string.IsNullOrEmpty(playerId)) return;
            if (Grants.TryGetValue(playerId, out var had) && had.flags == (int)flags && (string.IsNullOrEmpty(handle) || had.handle == handle)) return;
            Grants[playerId] = ((int)flags, string.IsNullOrEmpty(handle) ? had.handle ?? "" : handle.Replace('\t', ' ').Replace('\n', ' '));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, Grants.Select(kv => kv.Key + "\t" + kv.Value.flags + "\t" + kv.Value.handle).ToArray());
                Log.Info("party grant for " + playerId + ": " + flags);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Error("could not save the party's grants; this grant holds for this campaign only (UCU keeps it there)", e);
            }
        }
    }

    /// <summary>Every grant the host gives (UCU's MULTIPLAYER panel) is the party's too.</summary>
    [HarmonyPatch(typeof(CampaignSessionHost), nameof(CampaignSessionHost.SetPermissions))]
    internal static class PartyGrantRecordPatch
    {
        internal static readonly AccessTools.FieldRef<CampaignSessionHost, Dictionary<string, CampaignPermission>> PermissionsRef =
            AccessTools.FieldRefAccess<CampaignSessionHost, Dictionary<string, CampaignPermission>>("permissions");

        static void Postfix(CampaignSessionHost __instance, string playerId)
        {
            try
            {
                Dictionary<string, CampaignPermission> permissions = PermissionsRef(__instance);
                if (permissions == null || string.IsNullOrEmpty(playerId) || !permissions.TryGetValue(playerId, out CampaignPermission now)) return; // UCU refused it
                Party.Record(playerId, now, CoopMenu.NameOf(playerId));
            }
            catch (Exception e) { Log.Error("could not keep the grant for the party", e); }
        }
    }

    /// <summary>A player connecting in any campaign gets the party's grant for them; the first time, they are recorded
    /// with what UCU gave them, which marks them admitted.</summary>
    [HarmonyPatch(typeof(CampaignSessionHost), nameof(CampaignSessionHost.OnClientConnected))]
    internal static class PartyGrantApplyPatch
    {
        static void Postfix(NetworkSession session)
        {
            try
            {
                CampaignSessionHost host = CampaignSessionHost.Active;
                string id = session?.PlayerID;
                if (host == null || string.IsNullOrEmpty(id) || id == CoopMenu.LocalId || host.IsBanned(id)) return;
                Party.GuestConnected();
                Dictionary<string, CampaignPermission> permissions = PartyGrantRecordPatch.PermissionsRef(host);
                if (permissions == null || !permissions.TryGetValue(id, out CampaignPermission current)) return; // UCU didn't take them
                if (!Party.TryGrant(id, out CampaignPermission grant)) { Party.Record(id, current, CoopMenu.NameOf(id)); return; }
                if (grant == current) return;
                host.SetPermissions(id, grant);
                Log.Info("party grant applied to " + id + ": " + grant + " (this campaign had " + current + ")");
            }
            catch (Exception e)
            {
                Log.Error("could not apply the party's grant; the host can set it in MULTIPLAYER", e);
            }
        }
    }
}
