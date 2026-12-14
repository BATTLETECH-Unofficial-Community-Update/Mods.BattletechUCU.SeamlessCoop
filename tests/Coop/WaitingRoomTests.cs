using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

using Mods.BattletechUCU.Coop;

namespace Mods.BattletechUCU.Coop.Tests;

/// <summary>The waiting room (owner, 2026-12-12, MOD7-T25): a party set up in PLAYERS at the main menu, before UCU can host.</summary>
public class WaitingRoomTests
{
    static KeyValuePair<ulong, string> M(ulong id, string name) => new KeyValuePair<ulong, string>(id, name);
    static string[] Names(List<KeyValuePair<ulong, string>> friends) => friends.Select(f => f.Value).ToArray();

    [Test]
    public void AWaitingFriendKeepsTheirSteamId() =>
        Assert.That(CoopRules.WaitingFriends(new[] { M(1, "Host"), M(7, "Ana") }, 1, null).Single().Key, Is.EqualTo(7UL));

    [Test]
    public void ASteamJoinCarriesItsSteamId()
    {
        Assert.That(CoopRules.SteamIdOfAddress("steam:76561198000000001"), Is.EqualTo(76561198000000001UL));
        Assert.That(CoopRules.SteamIdOfAddress("192.168.1.4"), Is.EqualTo(0UL));
        Assert.That(CoopRules.SteamIdOfAddress("steam:x"), Is.EqualTo(0UL));
        Assert.That(CoopRules.SteamIdOfAddress(null), Is.EqualTo(0UL));
    }

    [Test]
    public void FullControlSetsEveryGrantAndTakingItOffKeepsThem()
    {
        int all = CoopRules.ToggleGrant(0, CoopRules.FullControlBit, true);
        Assert.That(CoopRules.GrantBits.All(b => (all & b) != 0));
        int notFull = CoopRules.ToggleGrant(all, CoopRules.FullControlBit, false);
        Assert.That(notFull, Is.EqualTo(all & ~CoopRules.FullControlBit));
        Assert.That(CoopRules.ToggleGrant(0, 1 << 2, true), Is.EqualTo(1 << 2));
        Assert.That(CoopRules.ToggleGrant(1 << 2, 1 << 2, false), Is.EqualTo(0));
        Assert.That(CoopRules.GrantShownOn(CoopRules.FullControlBit, 1 << 0));
        Assert.That(CoopRules.GrantNames.Length, Is.EqualTo(CoopRules.GrantBits.Length));
    }


    [Test]
    public void TheHostAndConnectedPlayersAreNotWaiting()
    {
        var members = new[] { M(1, "Host"), M(2, "Ana"), M(3, "Ben"), M(4, "Cy") };
        Assert.That(Names(CoopRules.WaitingFriends(members, 1, new HashSet<ulong> { 3 })), Is.EqualTo(new[] { "Ana", "Cy" }));
    }

    [Test]
    public void AtMostThreeFriendsWaitAndEachOnce()
    {
        var members = new[] { M(2, "Ana"), M(2, "Ana"), M(3, "Ben"), M(4, "Cy"), M(5, "Di") };
        Assert.That(Names(CoopRules.WaitingFriends(members, 1, null)), Is.EqualTo(new[] { "Ana", "Ben", "Cy" }));
    }

    [Test]
    public void ANamelessMemberShowsTheirSteamId()
    {
        Assert.That(Names(CoopRules.WaitingFriends(new[] { M(76561198000000001, "") }, 1, null)), Is.EqualTo(new[] { "76561198000000001" }));
        Assert.That(Names(CoopRules.WaitingFriends(null, 1, null)), Is.Empty);
        Assert.That(Names(CoopRules.WaitingFriends(new[] { M(0, "nobody") }, 1, null)), Is.Empty);
    }


}
