using System;
using System.Collections.Generic;
using System.Linq;
using Mods.BattletechUCU.Coop;
using Mods.BattletechUCU.Shared;
using NUnit.Framework;
using Row = Mods.BattletechUCU.Coop.CoopRules.RosterRow;

/// <summary>When the mod starts hosting by itself, and when it lets a friend in.</summary>
public class HostingRulesTests
{
    // enabled, party, alreadyTried, uiReady, inBattle, isGuest, hosting, shipMoving
    [Test] public void OnTheShipWithACampaignLoadedItHosts() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, true, false, false, false, false));
    [Test] public void OffInModJsonItDoesnt() => Assert.That(CoopRules.ShouldAutoHost(false, true, false, true, false, false, false, false), Is.False);
    [Test] public void OncePerLoadedCampaign() => Assert.That(CoopRules.ShouldAutoHost(true, true, true, true, false, false, false, false), Is.False);
    [Test] public void NotBeforeTheShipIsOnScreen() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, false, false, false, false, false), Is.False);
    [Test] public void NotInBattle() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, true, true, false, false, false), Is.False);
    [Test] public void NeverAsAGuest() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, true, false, true, false, false), Is.False);
    [Test] public void NotTwice() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, true, false, false, true, false), Is.False);
    [Test] public void NeverWithoutAParty() => Assert.That(CoopRules.ShouldAutoHost(true, false, false, true, false, false, false, false), Is.False);
    [Test] public void NotWhileTheShipMoves() => Assert.That(CoopRules.ShouldAutoHost(true, true, false, true, false, false, false, true), Is.False);

    // Drop in, drop out (owner, 2026-12-11). enabled, party, modeOn, isGuest, hosting
    [Test] public void AContractStartingUnhostedIsHostedFirst() => Assert.That(CoopRules.ShouldHostBeforeContract(true, true, true, false, false));
    [Test] public void AContractStartingWhileHostingIsLeftAlone() => Assert.That(CoopRules.ShouldHostBeforeContract(true, true, true, false, true), Is.False);
    [Test] public void AGuestNeverHostsAContract() => Assert.That(CoopRules.ShouldHostBeforeContract(true, true, true, true, false), Is.False);
    [Test] public void NotWhenThisModesCoopModIsMissing() => Assert.That(CoopRules.ShouldHostBeforeContract(true, true, false, false, false), Is.False);
    [Test] public void NoContractIsHostedWithoutAParty() => Assert.That(CoopRules.ShouldHostBeforeContract(true, false, true, false, false), Is.False);
    [Test] public void NotWithAutoHostOff() => Assert.That(CoopRules.ShouldHostBeforeContract(false, true, true, false, false), Is.False);

    [Test] public void AFriendTheHostInvitedOrAdmittedIsLetIn() => Assert.That(CoopRules.ShouldAutoAccept(true, "F", banned: false, admitted: true));
    [Test] public void SomeoneNotInvitedGoesThroughUcusApproval() => Assert.That(CoopRules.ShouldAutoAccept(true, "F", banned: false, admitted: false), Is.False);
    [Test] public void ABannedPlayerIsNot() => Assert.That(CoopRules.ShouldAutoAccept(true, "F", banned: true, admitted: true), Is.False);
    [Test] public void OffTheHostApprovesInMultiplayer() => Assert.That(CoopRules.ShouldAutoAccept(false, "F", banned: false, admitted: true), Is.False);
    [Test] public void ARequestWithoutAnIdIsNot() => Assert.That(CoopRules.ShouldAutoAccept(true, "", banned: false, admitted: true), Is.False);


    [Test]
    public void TheHostIsToldWhoConnected()
    {
        Assert.That(CoopRules.ConnectedText("GunGreenEyes", inBattle: false), Does.StartWith("GunGreenEyes has connected.").And.Contain("OWNER").And.Contain("GRANTS"));
        Assert.That(CoopRules.ConnectedText("GunGreenEyes", inBattle: true), Does.Contain("watch this battle"));
        Assert.That(CoopRules.ConnectedText(null, false), Does.StartWith("A player has connected."));
    }

    static readonly DateTime T0 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    [Test] public void TheFriendKeepsWaitingForAHostAtTheMainMenu() => Assert.That(CoopRules.KeepWaitingForHost(T0, T0.AddSeconds(299), 300));
    [Test] public void ThenGivesUp() => Assert.That(CoopRules.KeepWaitingForHost(T0, T0.AddSeconds(300), 300), Is.False);
    [Test] public void ZeroMeansDontWait() => Assert.That(CoopRules.KeepWaitingForHost(T0, T0, 0), Is.False);
    [Test] public void NoStartMeansNotWaiting() => Assert.That(CoopRules.KeepWaitingForHost(default(DateTime), T0, 300), Is.False);
    [Test] public void AClockGoingBackwardsStops() => Assert.That(CoopRules.KeepWaitingForHost(T0, T0.AddSeconds(-1), 300), Is.False);
}
