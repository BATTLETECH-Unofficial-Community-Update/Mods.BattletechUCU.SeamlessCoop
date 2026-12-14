using System.Linq;
using System.Collections.Generic;
using Mods.BattletechUCU.Coop.BattleLog;
using NUnit.Framework;

public class LogRulesTests
{
    [Test]
    public void OwnersExampleReadsAsWritten()
    {
        Assert.That(LogRules.ShotLine("Griffin", "LeftArm", "PPC", 0.77f, "Commando", 1, 1, "CenterTorso"),
            Is.EqualTo("Griffin fires Left Arm-mounted PPC with 77% hit chance and strikes Commando in Center Torso."));
        Assert.That(LogRules.DamageLine("Commando", "energy", new[] { new KeyValuePair<string, float>("CenterTorso", 331) }, false),
            Is.EqualTo("Commando receives 331 energy weapon damage to Center Torso."));
    }

    [Test]
    public void MissesAndVolleys()
    {
        Assert.That(LogRules.ShotLine("Griffin", null, "PPC", 0.5f, "Commando", 1, 0, null), Is.EqualTo("Griffin fires PPC with 50% hit chance and misses Commando."));
        Assert.That(LogRules.ShotLine("Atlas", "LeftTorso", "LRM 20", 0.62f, "Commando", 20, 14, "LeftTorso"),
            Is.EqualTo("Atlas fires Left Torso-mounted LRM 20 with 62% hit chance at Commando: 14 of 20 strike."));
        Assert.That(LogRules.ShotLine("Atlas", null, "SRM 6", null, "Locust", 6, 0, null), Is.EqualTo("Atlas fires SRM 6 and misses Locust with all 6 shots."));
    }

    [Test]
    public void DamageSpreadAndStray()
    {
        var parts = new[] { new KeyValuePair<string, float>("LeftTorso", 16), new KeyValuePair<string, float>("CenterTorsoRear", 24.5f) };
        Assert.That(LogRules.DamageLine("Commando", "missile", parts, false), Is.EqualTo("Commando receives 40.5 missile weapon damage: Left Torso 16, Center Torso (rear) 24.5."));
        Assert.That(LogRules.DamageLine("Locust", null, new[] { new KeyValuePair<string, float>("LeftLeg", 4) }, true), Is.EqualTo("Stray shot: Locust receives 4 damage to Left Leg."));
        Assert.That(LogRules.DamageLine("Locust", null, new KeyValuePair<string, float>[0], false), Is.Null);
    }

    [Test]
    public void MovesOrdersMeleeAndNotices()
    {
        Assert.That(LogRules.MoveLine("Griffin", Move.Sprint, 141.6f), Is.EqualTo("Griffin sprints 142 m."));
        Assert.That(LogRules.MoveLine("Atlas", Move.Close, 80, "Commando"), Is.EqualTo("Atlas closes 80 m on Commando."));
        Assert.That(LogRules.OrderLine("Atlas", Order.SensorLock, "Commando"), Is.EqualTo("Atlas sensor-locks Commando."));
        Assert.That(LogRules.MeleeLine("Atlas", "Punch", null, 0.85f, "Commando", true, "LeftArm"), Is.EqualTo("Atlas punches Commando with 85% hit chance and strikes Left Arm."));
        Assert.That(LogRules.MeleeLine("Atlas", "DFA", null, null, "Commando", false, null), Is.EqualTo("Atlas drops on Commando (Death From Above) and misses."));
        Assert.That(LogRules.StatusLine("Commando", "LEFT ARM DESTROYED"), Is.EqualTo("Commando: Left arm destroyed."));
        Assert.That(LogRules.StatusLine("Atlas", "EVASIVE +2"), Is.EqualTo("Atlas: Evasive +2"));
        Assert.That(LogRules.TargetLine("Gideonkain's Griffin", "Commando", 4, "CenterTorso", true),
            Is.EqualTo("Gideonkain's Griffin targets Commando with 4 weapons, aiming at the Center Torso (Precision Strike)."));
    }

    [Test]
    public void NewestAtTheBottomOlderFadeToNothingAtTheTop()
    {
        // Owner, 2026-12-12: a message log, top to bottom, fading starts at the top.
        Assert.That(LogRules.Fade(180, 20, 200), Is.EqualTo(1), "the newest line, at the bottom, is solid");
        Assert.That(LogRules.Fade(90, 20, 200), Is.EqualTo(1), "halfway up: still solid");
        Assert.That(LogRules.Fade(15, 20, 200), Is.EqualTo(0.5f).Within(0.001), "in the top quarter: fading");
        Assert.That(LogRules.Fade(-10, 20, 200), Is.EqualTo(0), "at the top edge: transparent");
        Assert.That(LogRules.Fade(-50, 20, 200), Is.EqualTo(0), "above the top: trimmed");
    }

    [Test]
    public void TheFadeZoneFollowsTheWindowHeight()
    {
        Assert.That(LogRules.FadeZone(20, 800), Is.EqualTo(200), "a tall window fades over its top quarter");
        Assert.That(LogRules.FadeZone(20, 100), Is.EqualTo(40), "a short one over at least two lines");
        Assert.That(LogRules.FadeZone(20, 30), Is.EqualTo(30), "never more than the window");
        Assert.That(LogRules.Fade(200, 20, 800), Is.EqualTo(1), "tall window: solid just below the zone");
        Assert.That(LogRules.Fade(90, 20, 800), Is.EqualTo(0.5f).Within(0.001), "tall window: half way through the zone");
    }

    [Test]
    public void TheScrollBarCoversTheWholeBattle()
    {
        Assert.That(LogRules.Thumb(200, 200, 100, 0, 20), Is.EqualTo((0f, 200f)), "everything fits: the thumb fills the track");
        var newest = LogRules.Thumb(200, 200, 2000, 0, 20);
        Assert.That(newest.top + newest.height, Is.EqualTo(200).Within(0.001), "at the newest line the thumb is at the bottom");
        Assert.That(newest.height, Is.EqualTo(20).Within(0.001));
        var oldest = LogRules.Thumb(200, 200, 2000, 1800, 20);
        Assert.That(oldest.top, Is.EqualTo(0).Within(0.001), "scrolled to the first line: the thumb is at the top");
        Assert.That(LogRules.ScrollFor(0, 200, 20, 200, 2000), Is.EqualTo(1800).Within(0.001), "dragging the thumb up reaches the first line");
        Assert.That(LogRules.ScrollFor(180, 200, 20, 200, 2000), Is.EqualTo(0).Within(0.001), "at the bottom: the newest line");
        Assert.That(LogRules.Thumb(200, 200, 100000, 0, 20).height, Is.EqualTo(20), "a long battle keeps a thumb you can grab");
    }

    [Test]
    public void BookKeepsTheNewestAndSkipsRepeatedNotices()
    {
        var book = new LogBook { Max = 3 };
        foreach (string s in new[] { "a", "b", "b", "c", "d" }) book.Add(s, skipRepeat: true);
        Assert.That(book.Snapshot().ConvertAll(e => e.Text), Is.EqualTo(new[] { "b", "c", "d" }));
    }

    [Test]
    public void BookKeepsRepeatedShots()
    {
        var book = new LogBook();
        foreach (string s in new[] { "Atlas fires Medium Laser at Jenner: miss", "Atlas fires Medium Laser at Jenner: miss" }) book.Add(s);
        Assert.That(book.Snapshot().Count, Is.EqualTo(2), "two identical shots are two lines");
    }

    [Test]
    public void ChatLinesNameTheSeatAndSender()
    {
        Assert.That(LogRules.ChatLine(2, "Gideonkain", "on my way"), Is.EqualTo("P2 Gideonkain: on my way"));
        Assert.That(LogRules.ChatLine(0, "Visitor", "hi"), Is.EqualTo("Visitor: hi"));
        Assert.That(LogRules.ChatLine(1, null, "hi"), Is.EqualTo("P1: hi"));
        Assert.That(LogRules.ChatLine(3, "X", "  \n "), Is.Null, "nothing to say, no line");
        Assert.That(LogRules.ChatLine(3, "X", "two\nlines"), Is.EqualTo("P3 X: two lines"));
    }

    [Test]
    public void CritsDestroyedPartsAndInjuriesHaveTheirOwnSwitches()
    {
        Assert.That(LogRules.NoticeKind("CriticalHit"), Is.EqualTo(LogKind.Crit));
        Assert.That(LogRules.NoticeKind("ComponentDestroyed"), Is.EqualTo(LogKind.Destroyed));
        Assert.That(LogRules.NoticeKind("LocationDestroyed"), Is.EqualTo(LogKind.Destroyed));
        Assert.That(LogRules.NoticeKind("PilotInjury"), Is.EqualTo(LogKind.Injury));
        Assert.That(LogRules.NoticeKind("Fall"), Is.EqualTo(LogKind.Status));
    }

    [Test]
    public void AloneTheLogAnswersOminously() =>
        Assert.That(LogRules.AloneLine, Is.EqualTo("No one heard you... You are alone."));

    [Test]
    public void TypedChatIsOneTrimmedLineNoLongerThanUcuRelays()
    {
        Assert.That(LogRules.ChatText("  hello  "), Is.EqualTo("hello"));
        Assert.That(LogRules.ChatText("   "), Is.Null);
        Assert.That(LogRules.ChatText(null), Is.Null);
        Assert.That(LogRules.ChatText(new string('a', 400)).Length, Is.EqualTo(LogRules.ChatMax));
        Assert.That(LogRules.ChatMax, Is.EqualTo(256), "CampaignSessionHost.RelayChat cuts at 256");
    }

    [Test]
    public void EveryKindShowsByDefaultAndEachCanBeHidden()
    {
        var all = (LogKind[])System.Enum.GetValues(typeof(LogKind));
        Assert.That(LogRules.Kinds.Select(k => k.kind), Is.EquivalentTo(all), "CO-OP SETTINGS lists every kind once");
        foreach (LogKind k in all)
        {
            var e = new Entry { Text = "x", Kind = k };
            Assert.That(LogRules.Shows(e, _ => true, true), Is.True, k + " shows by default");
            Assert.That(LogRules.Shows(e, x => x != k, true), Is.False, k + " hidden");
        }
    }

    [Test]
    public void EnemiesOffHidesOnlyLinesAboutEnemies()
    {
        var enemyShot = new Entry { Text = "Locust fires", Kind = LogKind.Shot, Enemy = true };
        var ourShot = new Entry { Text = "Atlas fires", Kind = LogKind.Shot };
        Assert.That(LogRules.Shows(enemyShot, _ => true, false), Is.False);
        Assert.That(LogRules.Shows(ourShot, _ => true, false), Is.True);
    }

    [Test]
    public void TheBookKeepsKindsAndFilters()
    {
        var book = new LogBook();
        book.Add("P2 X: hi", null, kind: LogKind.Chat);
        book.Add("Atlas moves 144 m.", null, kind: LogKind.Move);
        Assert.That(book.Snapshot(e => e.Kind == LogKind.Chat).Select(e => e.Text), Is.EqualTo(new[] { "P2 X: hi" }));
        Assert.That(book.Snapshot().Count, Is.EqualTo(2), "hidden kinds are still recorded");
    }
}
