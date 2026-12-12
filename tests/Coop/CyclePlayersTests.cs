using System.Linq;
using System.Collections.Generic;
using Mods.BattletechUCU.Coop;
using Mods.BattletechUCU.Shared;
using NUnit.Framework;

public class CyclePlayersTests
{
    [TestCase(0, 1)]
    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 2)]
    [TestCase(-1, 0)]
    public void PretendOwner(int teamIndex, int player) => Assert.That(CoopRules.PretendPlayerOf(teamIndex), Is.EqualTo(player));

    [Test]
    public void AsPlayerOneOnlyMechsOneAndTwoAreYours()
    {
        Assert.That(CoopRules.IsOtherPretendPlayers(0, 1), Is.False);
        Assert.That(CoopRules.IsOtherPretendPlayers(1, 1), Is.False);
        Assert.That(CoopRules.IsOtherPretendPlayers(2, 1), Is.True);
        Assert.That(CoopRules.IsOtherPretendPlayers(3, 1), Is.True);
    }

    [Test]
    public void AsPlayerTwoOnlyMechsThreeAndFourAreYours()
    {
        Assert.That(CoopRules.IsOtherPretendPlayers(0, 2), Is.True);
        Assert.That(CoopRules.IsOtherPretendPlayers(1, 2), Is.True);
        Assert.That(CoopRules.IsOtherPretendPlayers(2, 2), Is.False);
        Assert.That(CoopRules.IsOtherPretendPlayers(3, 2), Is.False);
    }

    [Test] public void NotOnYourTeamIsNeverBlocked() => Assert.That(CoopRules.IsOtherPretendPlayers(-1, 1), Is.False);

    [Test]
    public void SwitchTogglesBetweenOneAndTwo()
    {
        Assert.That(CoopRules.NextPlayer(1, 2), Is.EqualTo(2));
        Assert.That(CoopRules.NextPlayer(2, 2), Is.EqualTo(1));
        Assert.That(CoopRules.NextPlayer(CoopRules.NextPlayer(1, 2), 2), Is.EqualTo(1));
    }

    [Test]
    public void PretendPlayersWatchConversationsAndOnlyP1Chooses()
    {
        Assert.That(CoopRules.PretendPlayerWatches(true, true, false, 2), Is.True, "acting as P2 you watch");
        Assert.That(CoopRules.PretendPlayerWatches(true, true, false, 4), Is.True);
        Assert.That(CoopRules.PretendPlayerWatches(true, true, false, 1), Is.False, "P1 is the host and chooses");
        Assert.That(CoopRules.PretendPlayerWatches(false, true, false, 2), Is.False, "Impersonate Player off");
        Assert.That(CoopRules.PretendPlayerWatches(true, false, false, 2), Is.False, "GuestWatchesConversations off");
        Assert.That(CoopRules.PretendPlayerWatches(true, true, true, 2), Is.False, "a real guest is handled by UCU's replay");
        Assert.That(CoopRules.PretendWatchText("P3"), Does.StartWith("You're P3: the host makes the choices"));
    }

    [Test]
    public void TheOnePcSecondPlayerHasItsOwnNameAndId()
    {
        Assert.That(CoopRules.SecondPlayerName("  Tester Two \r"), Is.EqualTo("Tester Two"));
        Assert.That(CoopRules.SecondPlayerName(""), Is.EqualTo("Player 2"));
        Assert.That(CoopRules.SecondPlayerName(null), Is.EqualTo("Player 2"));
        Assert.That(CoopRules.SecondPlayerName("<b>x</b>;DROP"), Is.EqualTo("bxbDROP"));
        Assert.That(CoopRules.SecondPlayerName(new string('a', 30)).Length, Is.EqualTo(20));
        Assert.That(CoopRules.SecondPlayerId("Tester Two"), Is.EqualTo("second-player-tester-two"));
    }

    [Test]
    public void FriendsWatchShipEventsToo()
    {
        Assert.That(CoopRules.RefuseGuestEventOp(true, "v1;eventchoose;12;key;1;opt"), Is.True, "the host makes the choice");
        Assert.That(CoopRules.RefuseGuestEventOp(true, "v1;eventdismiss;12;key"), Is.False, "closing the result is fine");
        Assert.That(CoopRules.RefuseGuestEventOp(false, "v1;eventchoose;12;key;1;opt"), Is.False, "GuestWatchesConversations off");
        Assert.That(CoopRules.RefuseGuestEventOp(true, null), Is.False);
        Assert.That(CoopRules.RefuseGuestEventOp(true, "v1;convochoose;3;k;0;1;2"), Is.False, "conversations have their own patch");
    }

    [Test]
    public void BattleLogLinesForImpersonateAndGear()
    {
        Assert.That(CoopRules.ImpersonateLine(true), Is.EqualTo("Impersonate Player on: F1-F4 switch between P1-P4."));
        Assert.That(CoopRules.ImpersonateLine(false), Is.EqualTo("Impersonate Player off."));
        Assert.That(CoopRules.GearLine(false, "Atlas AS7-D", "P2"), Is.EqualTo("Atlas AS7-D now belongs to P2."));
        Assert.That(CoopRules.GearLine(true, "Glitch", null), Is.EqualTo("MechWarrior Glitch belongs to nobody now."));
    }
}
