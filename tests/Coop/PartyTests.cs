using System.Linq;
using Mods.BattletechUCU.Coop;
using Mods.BattletechUCU.Shared;
using NUnit.Framework;

/// <summary>Forming the party, arranging its seats, and seats owning Mechs (1:M) or spectating, on the ship and in battle.</summary>
[NonParallelizable]
public class PartyTests
{

    // ---- seats: the host arranges them

    [Test]
    public void MovingIntoAnOpenSeatLeavesTheOldOneOpen()
    {
        var book = new CoopRules.SeatBook();
        book.Seat(new[] { "a", "b" });
        Assert.That(book.Move("a", 4, new[] { "a", "b" }), Is.True);
        Assert.That(book.Seat(new[] { "a", "b" }), Is.EqualTo(new[] { "", null, "b", "a" }));
    }

    [Test]
    public void MovingIntoATakenSeatSwapsThePlayers()
    {
        var book = new CoopRules.SeatBook();
        book.Seat(new[] { "a", "b", "c" });
        Assert.That(book.Move("c", 2, new[] { "a", "b", "c" }), Is.True);
        Assert.That(book.SeatOf("c"), Is.EqualTo(2));
        Assert.That(book.SeatOf("a"), Is.EqualTo(4));
        Assert.That(book.Seat(new[] { "a", "b", "c" }), Is.EqualTo(new[] { "", "c", "b", "a" }));
    }

    [Test]
    public void TakingTheSeatOfSomeoneAwayForgetsThem_TheyGetAFreeSeatOnReturn()
    {
        var book = new CoopRules.SeatBook();
        book.Seat(new[] { "a", "b" });
        Assert.That(book.Move("a", 3, new[] { "a" }), Is.True); // b is away
        Assert.That(book.SeatOf("b"), Is.EqualTo(0));
        Assert.That(book.Seat(new[] { "a", "b" }), Is.EqualTo(new[] { "", "b", "a", null }));
    }

    [TestCase(1, TestName = "the host's seat")]
    [TestCase(5, TestName = "no fifth seat")]
    [TestCase(2, TestName = "already there")]
    public void RefusedMoves(int seat)
    {
        var book = new CoopRules.SeatBook();
        book.Seat(new[] { "a" });
        Assert.That(book.Move("a", seat, new[] { "a" }), Is.False);
        Assert.That(book.SeatOf("a"), Is.EqualTo(2));
    }


    // ---- seats own Mechs: any number, or none

    // ---- in battle: the plan decides, between turns





    // ---- the next step, for the host and for guests

}
