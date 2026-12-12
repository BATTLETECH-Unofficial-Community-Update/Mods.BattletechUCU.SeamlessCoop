using System;
using System.Collections.Generic;
using System.Linq;
using Mods.BattletechUCU.Coop;
using Mods.BattletechUCU.Shared;
using NUnit.Framework;

/// <summary>NewPlayersSpectate: a new player has no Mechs until the host gives them one.</summary>
[NonParallelizable]
public class SpectatorTests
{
    [SetUp] public void Spectate() => LanceSplit.UseDefaults(true);
    [TearDown] public void Classic() => LanceSplit.UseDefaults(false);

    [Test]
    public void TheHostStartsWithEveryMech()
    {
        for (int slot = 0; slot < 12; slot++)
            Assert.That(LanceSplit.OwnerOf(slot, slotHasMech: true, guestConnected: true), Is.EqualTo(SlotOwner.Host));
        Assert.That(LanceSplit.Spectates(SlotOwner.Guest, 4), Is.True);
    }

    [Test]
    public void TheTextsSayTheyAreSpectating()
    {
        Assert.That(CoopRules.ConnectedText("Gun", true), Does.Contain("spectate"));
        Assert.That(CoopRules.JoinableLine(), Does.Contain("spectate"));
        Assert.That(CoopRules.HelpText(1, false), Does.Contain("watch"));
    }

    [Test]
    public void ThePlanTheGuestReceivesKeepsSpectating()
    {
        LanceSplit.SetPlan(null);
        Assert.That(LanceSplit.Plan, Has.All.EqualTo(SlotOwner.Host));
    }

}
