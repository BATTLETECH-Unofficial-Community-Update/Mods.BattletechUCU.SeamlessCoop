using System;
using BattleTech.UI;
using HarmonyLib;

using Mods.BattletechUCU.Shared;

namespace Mods.BattletechUCU.Coop.Patches
{
    /// <summary>A party notice (a friend connected or left, an invite that could not be joined) in the game's own popup.</summary>
    internal static class Notice
    {
        static readonly System.Reflection.MethodInfo AddButton = AccessTools.Method(typeof(GenericPopupBuilder), "AddButton");

        internal static void Show(string title, string body)
        {
            try
            {
                GenericPopupBuilder popup = GenericPopupBuilder.Create(title, CoopRules.LeftAligned(body));
                // AddButton(content, onPress, closeOnPress, hotkey): its last parameter is an InControl type, so by reflection.
                AddButton?.Invoke(popup, new object[] { "OK", null, true, null });
                popup.CancelOnEscape().AddFader().Render();
            }
            catch (Exception e)
            {
                Log.Error("could not show the co-op notice: " + title, e);
            }
        }
    }
}
