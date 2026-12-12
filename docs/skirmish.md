# Skirmish co-op: design

Was the SkirmishCoop mod; since 2026-12-11 part of SeamlessCoop (setting `SkirmishCoop`, COOP > OPTIONS > MODES). "With SkirmishCoop" below means with Skirmish co-op on.

Goal (owner, 2026-12-10): Skirmish as the game plays it, for a party of up to four. Each party member is put on any team: all together against the AI, against each other, or both (2v2, 3 vs 1 plus the AI, ...).

## What UCU has today (2.4.5-5B, from its code)
- **Multiplayer skirmish is one player against one player.**
  - `MultiplayerLobbyState` holds a `Host` and one `Opponent`.
  - `MultiplayerLobbySettings` holds the map, mood, lance size, turn limit and stock-Mechs rule.
  - Each side is its own team, commanded by one person.
- **Co-op battle is Campaign and Career only.**
  - `NetworkGameInstance.IsCoopCombat` is set where a campaign contract launches.
  - `CoopUnitMap` then says which player commands each unit. `OwnersByUnitGuid` is keyed by unit, not by team. `SlotOwners` / `GuidBySlot` cover the player's lance.
  - `CoopActivationGate`, `CoopReserve` and `CoopPendingOrders` keep every game in step.
- **Both the AI and the command checks assume one shared player team against AI teams.**
  - `AITeam` drives every unit of its team.
  - The HUD lets a player command only units of `combat.LocalPlayerTeam` that `CoopUnitMap.IsMine` gives them.

## The design
A skirmish launched from the party is a co-op battle (`IsCoopCombat`) with every lance a team, and each seat commands units on any team.

1. **Lobby (COOP window, a SKIRMISH tab; reuses the COOP screen):**
   - The host picks the map and mood as in Skirmish and builds up to four lances.
   - Each lance gets a team (Team A, Team B, AI) and each Mech a seat, the same way the lance plan works now.
2. **Launch:**
   - The host starts the skirmish through UCU's co-op launch path, not the 1v1 lobby, so every party member joins one co-op battle.
   - The team assignment travels in the launch payload, as the lance plan does today.
3. **Command:**
   - `CoopUnitMap.OwnersByUnitGuid` maps every player-commanded unit, on any team, to its seat.
   - Two patches are needed:
     1. `AITeam` skips units a player commands.
     2. The HUD's command check accepts units the local player owns on any team, not only `LocalPlayerTeam`.
4. **Turns:**
   - Teams activate in the game's own order.
   - Within a team, the existing co-op activation gate lets each owner move their units.
   - A team with no AI units waits for its players, as a player team does now.
5. **Vision and fog:**
   - Each player sees what their own team sees. This needs a per-player view of `LocalPlayerTeam` for visibility only, which is the riskiest part, because the game draws fog from one team.
6. **Determinism:**
   - Nothing decides on only one player's game. Every choice goes through UCU's co-op order stream, as in Campaign co-op.

## Phase 1 as built (2026-12-10, from UCU 2.4.5-5B's code; not yet played)
- **Host side:**
  - The skirmish screen (`SkirmishSettings_Beta.LaunchMap`) calls `Contract.Accept()`, which publishes `ReportContractAcceptedMessage`.
  - UCU's `NetworkGameInstance.OnReportContractAccepted` turns that into a co-op battle when the host's campaign session is up (`IsCampaignHost`, `HasCoopUnitMapSource`).
  - `BeginCoopContract` builds the unit map from the Player 1 lance, sends `MatchLaunchReady`, and sends every guest `StartGame` with the contract.
  - During co-op combat `TeamGUID` is Player 1's (`bf40fd39-...`), which is also the skirmish screen's player lance.
- **Guest side:** `GameContractModule.HandleMessage(StartGame)` launches the contract. Its `LaunchContract` already handles skirmish contracts (`IsSkirmish`), because UCU's 1v1 multiplayer skirmish uses the same message.
- **Session:** the party's session stays up at the main menu (`CampaignSessionHost.Update` returns while there's no simulation; nothing closes it). CampaignCoop or CareerCoop gathers the party.
- **The gate:**
  - Shared's `SkirmishGatePatch` lets that happen only when SkirmishCoop sets `ModFlags.SkirmishCoop`.
  - Without SkirmishCoop, the handler is skipped for skirmish contracts, so the host plays alone and the rule "a mode without its co-op mod plays as in the game" holds.
  - Campaign and career contracts are untouched.
- **To check in the game:**
  1. Load a campaign and get a friend connected, or turn on Impersonate Player.
  2. Quit to the main menu and start Skirmish.
  3. Check the guest is pulled into the battle with the host's lance.
  4. Check who commands which Mech (UCU's `ResolveSlotOwners`; the seat plan isn't applied in Skirmish yet).
  5. Check the guest's `ActiveSession.Settings` (the campaign session's `LobbySettings`, maybe null) doesn't break a skirmish setting such as the turn limit.

## Phases
1. **All players on one team against the AI, in Skirmish (built, not yet played).** This is Campaign co-op's battle in Skirmish's lobby, and the smallest step: no new team logic.
2. **Players against the AI and each other, with shared vision.** This adds the `AITeam` skip and the any-team command check.
3. **Per-team vision (fog per player).**

## Risks
- UCU's desync detector (`CoopDesyncDetector`) compares the games each turn. A player-commanded unit on an AI team must leave no trace of AI thinking on one side.
- The 1v1 multiplayer skirmish stays as UCU makes it. SkirmishCoop is entered from COOP only (pause-and-hide: without SkirmishCoop, Skirmish is untouched).

## Step 1 as built (2026-12-10): the team plan
- COOP > PLAYERS > TEAMS (shown only with SkirmishCoop installed): the host puts each seat on Team 1 or Team 2; guests see it read-only. All on Team 1 is co-op against the AI; any split is player against player.
- Shared: `CoopRules.TeamOf/NewTeamPlan/EncodeTeams/DecodeTeams/SkirmishTeamsText` (tested in `SkirmishTeamsTests`), `SkirmishTeams` keeps the host's plan and sends it to every guest (`ccoop|teams|v1|1,2,1,2`), also whenever the seats are sent.
- Not yet used in battle: a skirmish still launches as co-op against the AI. Steps 2-6 (launch payload, command on any team, AI skipping player units, per-player fog) are next.

## Skirmish from the ship (2026-12-11, owner's choice; drop in, drop out)
- **Why:** a co-op Skirmish must let a friend join, drop and rejoin at any time, as every Campaign and Career battle
  does. UCU's party hosting only runs with a campaign loaded: `CampaignSessionHost.OpenInternal` throws without a
  `SimGameState`, `CampaignSessionHost.Update` (pumps, reconcile, rejoins) returns while `Simulation == null`, and the
  snapshot a joiner gets (`SerializeSnapshot`) is built from `game.Simulation`. A skirmish started from the main menu has
  no campaign, so nobody could ever join it (not even after quitting a hosted campaign: the session stops updating).
- **What:** COOP > PLAYERS > SKIRMISH on the ship (host; shown with SkirmishCoop installed) lists the skirmish maps
  (`MetadataDatabase.GetReleasedMapsAndEncounters`, as `SkirmishMapModule`) with LAUNCH (click twice). Shared's
  `ShipSkirmish` launches it as UCU's `SkirmishSettings_Beta.LaunchMap` does (a skirmish `Contract`, the lances, `Accept`,
  `LaunchContract`), after hosting if nobody hosts: `Accept` makes it a co-op battle (`OnReportContractAccepted`,
  `SkirmishGatePatch`), so everyone joins and rejoins as in a contract.
- **Lances:** the party's: the last mission's Mechs and MechWarriors (`SimGameState.LastUsedMechs/LastUsedPilots`, else
  the bay in order), up to four, as copies (`new MechDef(def, def.GUID)`, `PilotDef` copy) so the campaign is never
  touched. The AI's: for each party Mech the stock skirmish Mech closest in tonnage (`MechValidationRules.MechIsValidForSkirmish`,
  not `unit_unlocked`), with skirmish MechWarriors, picked the same way on every game.
- **Afterwards:** `SimGameState.ResolveCompleteContract` needs `Contract.Override`, which a skirmish lacks, so
  `SkirmishNeverResolvedPatch` never hands it a ship skirmish (no pay, damage, injuries or XP reach the campaign;
  `Contract.CompleteContract` already skips non-campaign contracts). The skirmish results screen's CONTINUE
  (`AAR_SkirmishResult_Screen.OnCompleted`, which loads the main menu) goes back to the ship instead
  (`SkirmishBackToShipPatch`, as `MissionResults.ConfirmResults` does for a contract).
- **To check in the game:** host on the ship, COOP > PLAYERS > SKIRMISH > LAUNCH; a friend joins mid-battle; win; CONTINUE
  returns everyone to the ship with the campaign unchanged (C-Bills, Mechs, MechWarriors). Guests' results screens follow
  UCU's co-op results flow (`CampaignMissionViews.ShowResult`): check they reach the ship too.
- The main menu's Skirmish stays UCU's own (single player and 1v1 multiplayer).

