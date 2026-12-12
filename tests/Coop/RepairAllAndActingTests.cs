using System;
using System.Collections.Generic;
using System.Linq;
using Mods.BattletechUCU.Coop;
using Mods.BattletechUCU.Shared;
using NUnit.Framework;

/// <summary>CHEATS > REPAIR ALL on the ship, and acting as the impersonated Player 2 on the ship.</summary>
public class RepairAllAndActingTests
{
    [Test]
    public void RepairedCount()
    {
        Assert.That(CoopRules.RepairedText(1), Is.EqualTo("1 Mech repaired."));
        Assert.That(CoopRules.RepairedText(6), Is.EqualTo("6 Mechs repaired."));
    }
}
