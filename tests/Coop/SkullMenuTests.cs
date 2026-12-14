using System.Collections.Generic;
using System.Linq;
using Mods.BattletechUCU.Coop;
using NUnit.Framework;

/// <summary>
/// The SKULL MENU decides who controls which Mech (owner, 2026-12-12: "whoever fields the Mechs doesn't matter, it
/// matters what is configured in the SKULL MENU"): lance slots M1-M4 by the plan, dealt by player count, rearranged by
/// the host in PLAYERS.
/// </summary>
public class SkullMenuTests
{
    static SlotOwner[] Plan(params int[] seats) => seats.Select(s => (SlotOwner)s).ToArray();











}
