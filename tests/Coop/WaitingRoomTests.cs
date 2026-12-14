using System.Collections.Generic;
using NUnit.Framework;

using Mods.BattletechUCU.Coop;

namespace Mods.BattletechUCU.Coop.Tests;

/// <summary>The waiting room (owner, 2026-12-12, MOD7-T25): a party set up in PLAYERS at the main menu, before UCU can host.</summary>
public class WaitingRoomTests
{
    static KeyValuePair<ulong, string> M(ulong id, string name) => new KeyValuePair<ulong, string>(id, name);

    [Test]
    public void TheHostAndConnectedPlayersAreNotWaiting()
    {
        var members = new[] { M(1, "Host"), M(2, "Ana"), M(3, "Ben"), M(4, "Cy") };
        Assert.That(CoopRules.WaitingNames(members, 1, new HashSet<ulong> { 3 }), Is.EqualTo(new[] { "Ana", "Cy" }));
    }

    [Test]
    public void AtMostThreeFriendsWaitAndEachOnce()
    {
        var members = new[] { M(2, "Ana"), M(2, "Ana"), M(3, "Ben"), M(4, "Cy"), M(5, "Di") };
        Assert.That(CoopRules.WaitingNames(members, 1, null), Is.EqualTo(new[] { "Ana", "Ben", "Cy" }));
    }

    [Test]
    public void ANamelessMemberShowsTheirSteamId()
    {
        Assert.That(CoopRules.WaitingNames(new[] { M(76561198000000001, "") }, 1, null), Is.EqualTo(new[] { "76561198000000001" }));
        Assert.That(CoopRules.WaitingNames(null, 1, null), Is.Empty);
        Assert.That(CoopRules.WaitingNames(new[] { M(0, "nobody") }, 1, null), Is.Empty);
    }


}
