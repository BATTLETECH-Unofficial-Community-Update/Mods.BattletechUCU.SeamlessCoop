using System;
using Mods.BattletechUCU.Coop;
using NUnit.Framework;

// MULTIPLAYER > Local Network: one row per host, not one per network adapter (owner, 2026-12-12, MOD7-T56).
public class LanListTests
{
    static readonly DateTime At = new DateTime(2026, 12, 12, 20, 18, 23, DateTimeKind.Utc);

    [Test]
    public void TheSameHostPortAndStartIsOneGame() =>
        Assert.That(CoopRules.SameLanGame("76561198000000001", 16052, At, "76561198000000001", 16052, At), Is.True);

    [Test]
    public void AnotherHostPortOrStartIsAnotherGame()
    {
        Assert.That(CoopRules.SameLanGame("76561198000000001", 16052, At, "76561198000000002", 16052, At), Is.False, "another host");
        Assert.That(CoopRules.SameLanGame("76561198000000001", 16052, At, "76561198000000001", 16053, At), Is.False, "another port: a second copy hosting");
        Assert.That(CoopRules.SameLanGame("76561198000000001", 16052, At, "76561198000000001", 16052, At.AddSeconds(5)), Is.False, "hosted again");
    }

    [Test]
    public void NoHostIdNeverMatches() =>
        Assert.That(CoopRules.SameLanGame("", 16052, At, "", 16052, At), Is.False);
}
