using System;
using System.Reflection;
using BattleTech;
using BattleTech.Network.Client;
using BattleTech.Network.Server;
using HarmonyLib;

using Mods.BattletechUCU.Coop.Patches;
using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.BattleLog
{
    /// <summary>
    /// Chat between the players, in the battle log (owner, 2026-12-12: "make the enter key open a text cursor to allow
    /// players to send messages to each other while playing multiplayer"). It rides UCU's own campaign chat: a message is
    /// the game's ChatMessage on its MessageCenter; UCU's client ChatMessageHandler sends it to the host, whose
    /// CampaignSessionHost.RelayChat sends it to every session, the sender's own included, so every player (the sender
    /// too) gets it back once as a ChatMessage that isn't LocalOrigin. That one is written to the log, in the sender's seat
    /// colour. The game's own chat (UCU's campaign chat panel, the battle HUD's chat box) is off whenever the log runs
    /// (owner, 2026-12-12: "when this mod is running the vanilla chat isn't working, all content goes through
    /// SeamlessCoop chat"); it comes back while the log is off (its default) or can't run (LogWindow.ChatIsOurs), so there is
    /// always a chat.
    /// While the chat line is open the game's key actions (BTInput's InControl action sets) are off, so typing doesn't
    /// move the camera or give orders.
    /// </summary>
    internal static class Chat
    {
        static bool _listening;

        /// <summary>Someone else can read what is sent: hosting with a friend connected, or a guest in a session.</summary>
        internal static bool CanSend =>
            (CampaignSessionHost.Active != null && CampaignSessionHost.HasJoinedClients) || (CampaignSessionClient.Current?.IsCampaignSession ?? false);

        /// <summary>Every frame: listen once the game's MessageCenter exists (it lives as long as the game).</summary>
        internal static void Tick()
        {
            if (_listening) return;
            MessageCenter mc = UnityGameInstance.BattleTechGame?.MessageCenter;
            if (mc == null) return;
            mc.AddSubscriber(MessageCenterMessageType.OnChatMessage, OnChat);
            _listening = true;
            Log.Info("chat: listening (ENTER opens the chat line in the battle log)");
        }

        /// <summary>Sends a message to every player. Alone (owner, 2026-12-12: "even if no one is in PLAYERS let the
        /// user send a message"), it is written to this player's log, answered by LogRules.AloneLine.</summary>
        internal static void Send(string typed)
        {
            string text = LogRules.ChatText(typed);
            if (text == null) return;
            GameInstance game = UnityGameInstance.BattleTechGame;
            if (game?.MessageCenter == null || !CanSend)
            {
                int seat = Math.Max(1, Seats.NumberOf(CoopMenu.LocalId));
                LogRules.Book.Add(LogRules.ChatLine(seat, CoopMenu.NameOf(CoopMenu.LocalId), text), LogOptions.SeatHex(seat), kind: LogKind.Chat);
                LogRules.Book.Add(LogRules.AloneLine, LogRules.AloneColour, kind: LogKind.Chat);
                Log.Info("chat: nobody else is here; written to this log only");
                return;
            }
            string me = CoopMenu.NameOf(CoopMenu.LocalId);
            game.MessageCenter.PublishMessage(new ChatMessage(me, text));
            Log.Info("chat: sent " + text.Length + " characters");
        }

        static void OnChat(MessageCenterMessage message)
        {
            try
            {
                if (!(message is ChatMessage chat) || chat.LocalOrigin || !LogWindow.Allowed) return;
                if (chat.SystemMessage)
                {
                    // The game's own notices ("{name} has connected"): a co-op event.
                    Feed.Post(chat.Message);
                    return;
                }
                int seat = Seats.NumberOf(chat.PlayerID);
                string line = LogRules.ChatLine(seat, chat.SenderName, chat.Message);
                if (line == null) return;
                LogRules.Book.Add(line, seat >= 1 ? LogOptions.SeatHex(seat) : Feed.PostedColour, kind: LogKind.Chat);
                Log.Info("chat: a message from " + (seat >= 1 ? "P" + seat : "a player without a seat") + " (" + (chat.Message ?? "").Length + " characters)");
                LogWindow.Ensure();
            }
            catch (Exception e) { Log.Error("chat: could not write a message to the log", e); }
        }

        // ------------------------------------------------------------------ the game's keys while typing

        static readonly FieldInfo DynamicSet = AccessTools.Field(typeof(BTInput), "DynamicActions");
        static readonly FieldInfo StaticSet = AccessTools.Field(typeof(BTInput), "StaticActions");
        static bool _blocked;

        /// <summary>Switches the game's key actions off while the chat line is open, and back on after.</summary>
        internal static void BlockGameKeys(bool block)
        {
            if (block == _blocked) return;
            _blocked = block;
            try
            {
                foreach (FieldInfo f in new[] { DynamicSet, StaticSet })
                {
                    object set = f?.GetValue(BTInput.Instance);
                    PropertyInfo enabled = set == null ? null : AccessTools.Property(set.GetType(), "Enabled");
                    enabled?.SetValue(set, !block, null);
                }
            }
            catch (Exception e) { Log.Error("chat: could not " + (block ? "pause" : "restore") + " the game's keys", e); }
        }
    }

    /// <summary>UCU's own chat panel is off while the log runs and is on: one place for chat.</summary>
    [HarmonyPatch]
    internal static class HideUcuChatPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("BattleTech.UI.CampaignChat"), "Tick");

        static bool Prefix()
        {
            try { return !LogWindow.ChatIsOurs; }
            catch { return true; }
        }
    }

    /// <summary>The battle HUD's chat box is off while the log runs: no toggle key, no ENTER to send, kept hidden.</summary>
    [HarmonyPatch(typeof(BattleTech.UI.CombatChatModule), "Update")]
    internal static class CombatChatOffPatch
    {
        static bool Prefix(BattleTech.UI.CombatChatModule __instance)
        {
            try
            {
                if (!LogWindow.ChatIsOurs) return true;
                if (__instance.Visible) __instance.Visible = false;
                return false;
            }
            catch { return true; }
        }
    }

    /// <summary>Messages go to the log, not the battle HUD's chat lists (no second copy, no chat sound there).</summary>
    [HarmonyPatch(typeof(BattleTech.UI.CombatChatModule), "OnChatMessage")]
    internal static class CombatChatMessagesOffPatch
    {
        static bool Prefix()
        {
            try { return !LogWindow.ChatIsOurs; }
            catch { return true; }
        }
    }
}
