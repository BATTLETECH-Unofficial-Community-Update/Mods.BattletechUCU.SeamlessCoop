# Patch-target map (ticket E1)

This code is SeamlessCoop's `src\Coop` (patches in `src\Coop\Patches`, start-up in `src\Coop\CoopCore.cs`). From 2026-12-10 to 2026-12-11 it was BattletechUCU Shared's `src\Coop`, compiled into CampaignCoop and CareerCoop; it moved here when they merged into SeamlessCoop. File names below are unchanged.

Read from UCU's `Assembly-CSharp.dll` (the copy ModTek keeps in `BATTLETECH-UCU\Mods\.modtek\AssembliesShimmed`), decompiled with ilspycmd 8.2. Only names and behaviour are recorded here; no decompiled code is committed.

Checked against: UCU 2.4.6-5B (2026-12-11; see "UCU 2.4.4-5B", "UCU 2.4.5-5B" and "UCU 2.4.6-5B" below for what changed). `TARGET_VERSION.txt` holds that version. Re-check this file after every UCU update.

## UCU cut (2026-12-13/14): the party, nothing else
UCU ships this mod cut to the "seamless" party (Sam, 2026-12-13): no skip intros, manual, log/chat, cheats, settings
page, lance split, guest full access, guest saving, conversation mirroring or test rig. What is left and the UCU code it
rests on:
- `Party.Formed` (`Patches/Party.cs`): a friend waits in the host lobby or has connected this run. AutoHost,
  HostedBattlePatch and AnyBattleSavePatch do nothing without it, so single-player play is UCU's own.
- Grants: `CampaignSessionHost.SetPermissions(string, CampaignPermission)` (postfix `PartyGrantRecordPatch`, reads the
  private `permissions` dictionary) and `OnClientConnected(NetworkSession)` (postfix `PartyGrantApplyPatch`). Kept in
  `persistentDataPath/SeamlessCoop/party.tsv` by `steam:<id>` (else UCU player id). PLAYERS' GRANTS sets them, also for
  a friend still waiting at the main menu; UCU's MULTIPLAYER panel opens only from the Argo.
- Joins: `CampaignJoinGate.PendingJoin.Address` is the sender key; a Steam P2P join's is `steam:<id64>`
  (`SteamSocketEndpoint` incoming link `RemoteName`). `Party.Admitted`: a member of the host's friends-only Steam lobby
  (`SteamLobby._hostLobby`, live member read), a party entry, or UCU always-allow. Anyone else gets UCU's approval.
- A mid-battle joiner observes (`Player2SeatConnectPatch` gives no slots); UCU's OWNER popup assigns Mechs from the next drop.

## Co-op session (host side): `BattleTech.Network.Server.CampaignSessionHost`
- `static CampaignSessionHost Active`: the open session on the host, or null.
- `static CampaignSessionHost Open(GameServerConfiguration)`: what the MULTIPLAYER panel's Open button calls (`BattleTech.UI.CampaignMultiplayerPanel.OpenSession`).
- `private List<NetworkSession> clients`: connected guests (the host is not in it). `NetworkSession.PlayerID` is the guest's id.
- `private List<string> slotOwners`: one owner per lance slot. `""` = host, otherwise a guest's PlayerID.
- `private CampaignSetupState setup`: the open lance screen (null when closed). `setup.slots` are `CampaignSetupSlot { slot, mech, pilot, ownerId, ready, ... }`; `setup.launching` is set once Launch is pressed.
- `private HashSet<string> readyPlayers`.
- `public void SetSlotOwner(int slot, string playerId)`: what the lance screen's OWNER buttons call.
- `private void PushSetup()`: turns `slotOwners` into the rows sent to guests. Called by `UpdateMissionLance` (every 0.25 s from `BattleTech.UI.CampaignLanceSetup.Refresh`), `SetSlotOwner`, client connect and client disconnect. Not patched (the lance split was cut, 2026-12-13): UCU's own OWNER popup decides.
- `public void CompactSlotOwners(IList<int> filledSlots)`: at Launch (`CampaignLanceSetup.OnLaunch`), owners are compacted to the filled slots.
- `public string[] ResolveSlotOwners(int, string hostId)`: used by `BattleTechServerInstance` to build the combat `CoopUnitMap.SlotOwners`. A slot whose owner isn't connected goes to the host.

## Lance screen bridge: `BattleTech.UI.CampaignLanceSetup` (MonoBehaviour on `LanceConfiguratorPanel`)
- `Attach` → `BeginMissionSetup` (clears `slotOwners`). `Refresh` (0.25 s) → `SyncLance` → `UpdateMissionLance`. `OnOwnerClicked` → popup → `SetSlotOwner`. `OnDisable` → `EndMissionSetup`.

## Co-op battle saves: `BattleTech.Network.Server.CampaignCoopRecord`
- A JSON file `<Application.persistentDataPath>\campaign-sessions\<campaign InstanceGUID>.coop.json` (the folder beside `Player.log`), next to UCU's per-campaign sidecar `<InstanceGUID>.json` (permissions, bans, Always allow). It holds contract guid, host id, roster, `owners` (launch slot → player id), `bindings` (slot → unit guid), port and player cap.
- Written once per contract when combat starts (`CampaignSessionHost.PumpCoopRecord`) and deleted when the contract resolves (`DeleteCoopRecord`).
- On loading a battle save: `CampaignSessionHost.TryResumeFromSave(GameInstance, CombatGameState)` reads the record. If the contract and host match, it reopens the session (`OpenInternal`) and `ApplyReload` restores the owners by player id. Guests on the roster rejoin into their slots (`RestoreRejoinSlots`).
- `public static float ReloadWaitSeconds = 180`: after that, `EndReloadHold("wait-expired")` → `GiveSlotsToHost`. While `reloadHold` is on, `TurnDirector` holds activations (`RejoinHold`).
- Called from `GameInstance.LaunchContractFromSave(CombatGameState)` for **every** battle save, before `Combat.InitFromSave()`.

## Any battle save is co-op (`AnyBattleSavePatch.cs`, setting `BattleSavesAreCoop`)
- `AnyBattleSaveOpensCoopPatch` (prefix `TryResumeFromSave`): if the record is missing or is for another contract/host, write one (`CampaignCoopRecord.Save`): roster = host, owners = host ×4, no bindings. UCU then opens the session as for its own co-op saves. **Host only** (played 2026-12-12): a guest loads the host's join/rejoin snapshot through the same `LaunchContractFromSave` → `TryResumeFromSave`; when the patch wrote a record there naming the guest host, UCU opened a second session on the guest, which dropped the moment its Mechs were handed back. On `CampaignPermissions.IsClient` the prefix now skips UCU's resume (`__result = false`).
- `NoWaitOnBattleLoadPatch` (postfix `ApplyReload`): each absent roster player's slots → host (`CoopUnitMap.ReassignOwner`), then `reloadPending` is cleared, so `PumpReloadHold` ends the hold next frame ("all-returned"). `launchSlots` keeps their slots for the rejoin.
- `BindLoadedLancePatch` (postfix `GameInstance.LaunchContractFromSave`): a record without bindings → `CoopUnitMap.BindSlot(i, LocalPlayerTeam.units[i].GUID)`. UCU binds slot j to spawn point j's actor (`PlayerLanceSpawnerGameLogic.ContractInitialize`, guid = `<spawn point>.0`), and the lance spawns in that order.
- `Player2SeatRosterPatch` (postfix `IsContractRosterMember`): the join gate (`CampaignJoinGate.HandleRequest`, maybe off the main thread) refuses non-roster players during a contract. A player who may join (`CoopRules.CanJoinBattle`: not the host, not banned via `sidecar.Banned`, already in the battle or fewer than three others connected) is reported as a member. Only a static is set here.
- `Player2SeatAcceptPatch` (postfix `OnRequestArrived`): accepts that player's request (`server.JoinGate.Accept`).
- `EarlyCoopLoadersPatch` (postfix `GameInstance.Update`, once, while `Combat == null`): UCU's bootstrap (`BattleTechPortBootstrap.dll`, `ModBootstrap.RegisterSaveAdapters`) installs its co-op battle-load Harmony patches at boot only when `Mods\.port\bta-combat-saves.on` exists. Otherwise it stores arm/disarm `Action`s in AppDomain data (`BattleTech.UCU.CoopSaveAdapters.Arm.v1` / `.Disarm.v1`, `CombatSavesRuntimeGate`), and the `NetworkGameInstance.IsCoopCombat` setter → `NoteCoopCombat(true)` runs arm, which installs them on first use. `ApplyReload` sets `IsCoopCombat` inside `GameInstance.CreateCombatFromSave` → `LaunchContractFromSave` → `TryResumeFromSave`, and `ActorHydrateDeferral` patches `CreateCombatFromSave` itself: Harmony hangs (v3 black screen, Harmony log ends at "Writing prefixes" for that method). The patch runs arm then disarm at the main menu; later arms only toggle `MissionControlSaveCompat.SetBoxLoad`. The adapters check `SaveDataEnabled()` (co-op flag) themselves, so single player is unaffected.
- `Player2SeatConnectPatch` (prefix static `OnClientConnected`, main thread): adds them to `contractRoster` and sets `launchSlots[id]` = slots 2+. UCU marks any non-host session in a co-op battle as rejoining (`NetworkSessionManager`, `CMP9Rejoined`), queues `QueueRejoin`, and at a clean point between activations sends the battle and calls `RestoreRejoinSlots`, which gives them those slots. The guest's game adopts the map from `SendRejoinCoopState` (`CoopGameCommandMessageHandler`, payload `cmp9|coop|v1|`).

## Saves: `BattleTech.Save.SaveGameStructure.SaveGameStructure`
- `Save(GameInstance gameInstance, SaveReason saveReason, string saveNameOverride)`: every save (manual and auto) goes here, and each gets a new file id (`GetSaveFileID`), so saves don't overwrite each other. The load list shows `SaveNameOverride` if set, else a name from `SaveReason` (`SlotModel._GetDisplayText`). **Patched** by `CoopSaveNamePatch` (prefix: "COOP: " while `CampaignSessionHost.Active != null`).
- Autosave groups can drop their oldest autosaves when full (`Instance.HasSpace`, `SlotGroupFullBehavior`). That's retail behaviour; manual saves are kept.

## Co-op unit control in battle: `BattleTech.UI.CombatSelectionHandler`
- `public bool IsOtherPlayersUnit(AbstractActor actor)`: true for a teammate's unit in a co-op battle (from `CoopUnitMap.IsMine`). It gates clicking, next/previous selection and `HasAvailableUnits`. **Patched** (postfix) by `CyclePlayersOwnershipPatch` in solo test mode only.
- `public string OwnerNameOf(AbstractActor actor)`: the owner's name on dimmed portraits (`CombatHUDPortrait`) and in `CoopActivationGate`. It reads `CoopUnitMap`, which a single-player battle lacks. **Patched** (prefix) by `CyclePlayersNamePatch` in solo test mode only.
- `public void Init(CombatGameState Combat, CombatHUD HUD)`: the mod subscribes to `KeyPressedMessage` here. `ProcessInput` publishes one for every key pressed, with `KeyCode` = Unity's KeyCode name, e.g. "F1".
- F1 is unbound: the default bindings (`DynamicActions`, `StaticActions`) use no F-keys. `SimGameState_Debug` uses F5-F12 on the ship only.

## v1.4: Steam invites, auto-host, the Cooperative menu
- **Host a session like the MULTIPLAYER panel does** (`CampaignMultiplayerPanel.OpenSession`): `GameServerConfigurationFactory.Create(sim.CompanyName, Guid, ProfileManager.Instance.ActiveSession).SetLocalOnly(true).SetMaxPlayers(n).SetJoinGate(true).ToConfiguration()`, `GameBrowser.EnableCampaignDirect()`, `CampaignSessionHost.Open(config)`; refused while `TravelState == TRANSITION_ANIMATING`. `GameServerConfiguration` is in `BattleTech.Common.Models` (BattleTech.Common.dll): the mod calls the factory by reflection.
- **Steam lobby** (`BattleTech.Network.SteamLobby`, log rows `[R4-3]`): `OpenInternal` always calls `HostOpened(maxPlayers)` (guarded by `_hostWanted`, so a second call keeps the same lobby). `HandleLobbyCreated` sets lobby data `ucu_host` (host SteamID) and rich presence `connect = "+connect_lobby <id>"`: that's what Steam's Invite to Game / Join Game send. `OpenInviteDialog` = `SteamFriends.ActivateGameOverlayInviteDialog(lobby)` (nothing if no lobby yet: `HostLobbyReady`).
- **Friend's side:** `OnPresenceJoinRequested` / `OnLobbyJoinRequested` → `RequestJoin` (ignored if `CampaignSessionHost.Active != null` or `IsClient`: accept from the main menu) → `JoinLobby` → `HandleLobbyEntered` reads `ucu_host`, leaves the lobby, sets `_pendingHost` → `PumpJoin` (every frame from `SteamManager.Update`): at the main menu opens Join Campaign (`EnterCampaignMode`); with the browser up calls `GameBrowser.ProbeSteamHost(steamId)`, clearing `_pendingHost` when it returns true. `StartProbe` shows "Looking for the host..." and times out after 5 s into `OnProbeTimeout` (clears `_probeSteamTarget`, `_probePort`, `_probeAddresses`, `LoadingCurtain.Hide(bool)`, `ShowCantReach`). The mod's retry: skip `OnProbeTimeout`'s refusal and set `_pendingHost` again 3 s later.
- **Host's side:** `JoinGate.RequestArrived += OnRequestArrived` (in `OpenInternal`); `CampaignJoinGate.Accept(playerId)` approves a waiting request (`PendingJoin.Approved`). UCU only auto-accepts sidecar "always allow" players and reload rejoins; the mod accepts everyone not banned (`CampaignSidecar.Banned`). `OnClientConnected(NetworkSession)` is public static.
- **Roster:** `CampaignSessionHost.GetRoster()` skips the host (`PlayerInfo.IsHost`) and adds sidecar players who aren't connected (`connected = false`). Guest side: `CampaignSessionClient.Roster` (same entries), host name `NameOfPlayer` falls back to `LastHostName`.
- **Joining mid-battle:** UCU's gate refuses while `ContractRunning` unless `IsContractRosterMember`. UCU's contract roster is the host plus whoever is connected at launch (`RecordContractRoster`). The mod's join seat (`Player2Seat.ContractGuid`, AnyBattleSavePatch) is opened for battles loaded from a save and, since 2.4.5-5B, for every hosted co-op battle (`HostedBattleSeatPatch`), so a friend invited after launch gets in too.
- **Options menu** (`SimGameOptionsMenu`, ship and battle): `RefreshCampaignButtons(GameInstance)` clones `settings` into MULTIPLAYER at sibling index settings+1; the mod clones it again at +2 for COOP and hides MULTIPLAYER (private field `multiplayer`) after each refresh. `HBSButtonBase.OnClicked` is a public `UnityEvent`; `SetButtonLabel(HBSDOTweenButton, string)` is private static; `ReceiveButtonPress("Cancel")` closes the menu.
- **Per frame:** `GameInstance.Update(float)` runs at the main menu, on the ship and in battle (`SimGameState.Update` only on the ship).


## v1.5: joinable hosted battles, sync channel
- **Co-op battle at launch:** `NetworkGameInstance.OnReportContractAccepted` → `SetContractRunning(true)`, then if `BattleTechServerInstance.HasCoopUnitMapSource()` (= `CampaignSessionHost.HasJoinedClients`) → `IsCoopCombat = true`, `CoopUnitMap = BeginCoopContract(contract, hostId)`. `BeginCoopContract` only requires the host's own session; `ResolveSlotOwners` gives unconnected owners' slots to the host. `PumpCoopRecord` writes the `.coop.json` record once `IsCoopCombat` and slots are bound.
- **Mid-battle join:** `NetworkSessionManager.GetOrCreateSession` sets `CMP9Rejoined = Active != null && IsCoopCombat && not host`; `OnClientConnected` then `QueueRejoin`s during a running contract (needs `IsContractRosterMember`, which the Player 2 seat grants). So a joinable battle must be co-op from launch: the mod's `HostedBattleIsCoopPatch`.
- **Drop:** `CampaignSessionHost` (client-left) `CoopUnitMap.ReassignOwner(guest, host)` in a co-op battle. Rejoin gives slots back (`RestoreRejoinSlots`).
- **Mission end:** the guest doesn't end the battle itself: the host's `NotifyMissionResult` / return (`returnPending`) bring the guest back. Hence WIN MISSION is host-only in co-op.
- **Sync channel:** host `TrySendProtocolPayload(NetworkSession, string)` (private static) sends a `GameCommandNetworkMessage` (CampaignTick / RequestSettings) with a text payload; guest `CampaignSessionClient.HandleMessage(SocketConnection, NetworkMessage)` matches known prefixes, then tries tick/snapshot decoding, which rejects other text. The mod's payloads start `ccoop|` and are taken out in a prefix before UCU sees them.

## Four players and the persistent team
- UCU allows 4 (`CampaignMultiplayerPanel.DefaultMaxPlayers`); the mod hosts with `SetMaxPlayers(CoopRules.SessionSize(MaxPlayers))`, and `SteamLobby.HostOpened` / `CampaignCoopRecord.MaxPlayers` follow. `TryResumeFromSave` sizes a reopened session from the record's `MaxPlayers`, so the mod raises old records to 4.
- `GetRoster()` lists connected clients in connection order, then the sidecar's absent players: not a stable order, hence the mod's own `SeatBook`.
- `launchSlots[id]` is what `RestoreRejoinSlots` gives a (re)joining player; the mid-battle join sets it to the seat's planned slots and removes those slots from everyone else's list.
- Host at the main menu: `CampaignSessionHost.Update` returns while `game.Simulation == null`; nothing closes the session (only `Close()`, called by `CampaignMultiplayerPanel` and a failed `TryResumeFromSave`). Its `sidecar` stays the first campaign's.
- Guest snapshots: `CampaignSessionClient.FinishSet(GameInstanceSave save, int setVersion)` applies on top of a loaded sim (`StartApply`). For another `InstanceGUID` or `IsCareer`, the mod calls `StartResyncReload(save, setVersion)` instead (UCU's full reload: `LoadTransitioning.Load`, after sending "cmp9|resync-reset", which only resets that client's barrier token).
- No co-op data in saves (2026-12-11): `SimGameState.CompanyTags` goes into the save (`save.CompanyTags`, SimGameState Dehydrate/Rehydrate); older versions kept the plan and seat gear there as `BattletechUCU_plan_` / `BattletechUCU_gear_` tags. The mod no longer writes or reads them; the plan and gear stay in memory (`PlanInSave` keeps its name). `SaveGameStructure.Save` is no longer patched (the old `CoopSaveNamePatch` named saves "Campaign Coop: ...").

## UCU 2.4.4-5B
- **Free movement before contact:** `BattleTech.CoopActivationGate.OpenActor` and `CoopActivationHostGate` now return early (no hold) unless `combat.TurnDirector.IsInterleaved`. Before contact several players may move Mechs at once; the activation hold applies only once combat is interleaved.
- **Blocked Players:** the Multiplayer tab in Settings is gone; the block list is `BattleTech.UI.MultiplayerSettingsModule` (UIModule), opened by `public static void Open()` from `GameBrowser` and `CampaignMultiplayerPanel.ReceiveButtonPress("BlockedPlayers")`. The mod hides the campaign MULTIPLAYER panel, so COOP > PLAYERS (host) has BLOCKED PLAYERS, calling `Open` by reflection (`CoopMenu.OpenBlockedPlayers`). This is UCU's Steam/HBS block list, separate from the campaign sidecar's bans (`CampaignSidecar.Banned`).

## The game's UI look (CoopLook)
- `HBS.LazySingletonBehavior<BattleTech.UI.UIManager>`: `HasInstance` (check it first; `Instance` creates the manager), `Instance.UIColorRefs` (component `BattleTech.UI.UIColorRefs`, public `Color` fields: `white`, `whiteHalf`, `whiteQuarter`, `lightGray`, `medGray`, `darkGray`, `black`, `gold`, `orange`, `disabled`, `popupBackFillDark`, ...; `GetUIColor(UIColor)` maps the enum) and `Instance.UILookAndColorConstants` (`PopupBackfill`, `FadeToHalfBlack`, ... as `UIColorRef`).
- The Settings menu is `BattleTech.UI.SettingsMenu` (prefab `uixPrfPanl_settingsMenu`): a radio set of module buttons on the left (`navSet`), the module title (`currentModuleTitle`), modules shown with `ShowModule<T>()` (`GameSettingsModule`, `AudioSettingsModule`, ..., each a `UIModule, ISettingsModule`). UCU 2.4.4-5B's `MultiplayerSettingsModule` (prefab `uixPrfPanl_STG_multiplayerModule`) is opened on its own with `Open()`.
- Game text is TextMeshPro (`TMPro.TMP_Text.font` → `TMPro.TMP_FontAsset`, whose `sourceFontFile` is the Unity `Font` it was made from, when the asset kept it). The mod reads these by reflection; it doesn't reference TextMeshPro.
- Skirmish launch: `SkirmishSettings_Beta.LaunchMap` → `Contract.Accept()` publishes `ReportContractAcceptedMessage` → `NetworkGameInstance.OnReportContractAccepted` (private) starts co-op combat when `IsCampaignHost` and `HasCoopUnitMapSource()`. The guest's `GameContractModule.HandleMessage(StartGame)` → `LaunchContract` handles skirmish contracts. Gated by `SkirmishGatePatch`.

## UCU 2.4.5-5B
- **The guest's conversation replay clicks the host's answer itself:** `CampaignStoryClient.DriveReplay` finds the host's choice for the current node and calls `SGDialogOption.OnClick()` with the static `applyingTape` set; `OnClick` asks `InterceptOptionClick(index)`, which returns false while `applyingTape` (let it through) and true for the guest's own clicks while `replaying`. `GuestConversationClickPatch` must let the `applyingTape` click through, or the friend's conversation stops at the first choice (`AppliedSeq` is already set, so UCU never retries). `PatchTargetTests.UcuReplaysTheHostsConversationChoiceThroughTheClick` checks this.
- `CampaignStoryMirror.HandleChoose(host, session, id, args)` and `OnStart(manager, convoDef, header, sub, speaker, isGroup, exit, exitSub)` are unchanged; `HandleChoose` returns void.
- `CampaignJoinGate.Accept(playerId)` only sets `Approved` on the pending request: calling it twice (AutoAcceptJoinPatch and Player2SeatAcceptPatch) is harmless.
- `CampaignSessionClient.FinishSet` calls `StartResyncReload` itself only while `ResyncPending`; the mod's FollowHostToOtherCampaignPatch still handles another campaign.

## UCU 2.4.6-5B
- A launcher and graphics release (Mac launcher steps, official mods in the launcher's Mods tab, DLAA on DirectX 12). Compared with 2.4.5-5B by every member signature and method body of Assembly-CSharp.dll: `BattleTech.Core.ShaderFallbackCensus` gained a `RepeatSeconds` constant, and only one `BattleTech.Main` coroutine and `BattleTech.Rendering.UcuDlss.Render` changed. No type, member or method the mods patch or read changed; no code change was needed.

## Played in the game (MOD7-T2, 2026-12-12, UCU 2.4.7-5B)
Through Auto.GamePlay's BATTLETECH bridge (`Profile\coop-setup.sh`, `take-contract.sh`, `to-lance.sh`, `coop-fight.py`): the newest ship save, Impersonate Player on, a Mech and a MechWarrior per seat, F1-F4 to switch players.
- **F1-F4** reach `CyclePlayers.TickKeys` as real key presses (Windows SendInput) on the ship and in battle; each switch is logged and posted to the battle log. A locked desktop takes no key presses at all: the bridge's `battletech.PlayAs(n)` then does what the key does (`SetActing(n, "Fn")`).
- **Check-outs:** as each of P1-P4, every Mech through UCU's own Mech Bay gate (`CampaignMechLabHost.RefuseHostAction`) and every MechWarrior through the Barracks check-out: 32 of 32 right (only the seat's own player may change it). An unowned Mech or MechWarrior goes to the first player who changes it; the others are refused until it's checked back in.
- **Conversations:** as P2-P4 an answer click did nothing; P1's moved the conversation on. Before this, Impersonate Player let any pretend player answer: `GuestConversationClickPatch` now also refuses P2-P4 (`CoopRules.PretendPlayerWatches`).
- **Ship events** (`SGEventPanel`, e.g. the SHAKEDOWN staff briefing) were not covered at all: a real friend with full access could pick the answer. Now `GuestEventChoicePatch` refuses a friend's `eventchoose` on the host (`CampaignEventRequests.Apply`; `eventdismiss`, closing the result, stays free) and `PretendEventChoicePatch` refuses P2-P4's click (`SGEventPanel.OnOptionSelected` in the EVENT state).
- **Lance screen:** the PARTY panel used the ship's place and covered slot 1's OWNER button and the LANCE MUST NOT BE EMPTY line. The lance screen now has its own place ("Lance"), starting as the PARTY tab in the top-right corner (`CoopRules.OverlayStartsAsTab`; `FloatingPanel.ScreenDefault` in Shared). Each slot's OWNER followed its Mech's seat (P1's name, P2, P3, P4).
- **Battle:** each Mech's commander matched its seat; the bridge refuses to move another player's Mech, and the fight switched to each Mech's player before it moved.
- UCU: a travel contract's arrival popup is PROCEED / NOT YET; NOT YET leaves the contract waiting in Command Center as START. A ship event stops the days until someone answers it.

## The waiting room (MOD7-T25)
- UCU can't host without a save: `CampaignSessionHost.Open` throws "CMP-4: a campaign host needs a running SimGameState". A party at the main menu is therefore friends *waiting* for the host's save.
- Host: `Invite.MainMenuLobby` opens UCU's friends-only Steam lobby at the main menu (`SteamLobby.HostOpened`); the same lobby is handed to the session on load. `WaitingRoom` reads `SteamLobby._hostLobby`'s members (Steamworks.NET, referenced from the game's Managed folder) once a second, minus the host and connected players (`CoopRules.WaitingNames`).
- Guest: UCU's `SteamLobby.HandleLobbyEntered` reads `ucu_host` and leaves the lobby at once; `StayInHostLobbyPatch` joins it again (no CallResult, so UCU never sees it) while `_pendingHost` is set; `GuestWait.Joined` / `Stop` leave it.
- DIRECT ADDRESS: UCU's popup takes a SteamID (`steam:` or 17 digits), an address or `gog:`; `GameBrowser.StartProbe` probes once (5 s). `DirectAddressWaitPatch` (postfix on StartProbe) starts `GuestWait` (a Steam id: `Host`; an address: `Address`), `GuestWaitRetryPatch` swallows the timeout and `GuestWait.Tick` probes again every 3 s while Join Campaign is open. `JoinByAddress.WatchForLeave` doesn't press Back while `GuestWait.Waiting`.
- Rejoin: UCU's `PumpRejoins` sends the rejoin snapshot only at a turn boundary; an idle host leaves the rejoiner on the loading screen. `WaitingRoom.ReadRejoins` (UCU's `rejoinQueue` / `rejoinWaiting`, field `Player`) posts "<name> is rejoining: finish this Mech's turn" to the host's LOG after 3 s.
- Local Network list (MOD7-T56): `LanListPatch` (prefix `GameBrowser.LocalServerDiscovered`) drops an announcement
  already listed with the same `HostPlayerId`, `Port` and `CreationTime` (one arrives per network adapter); a DIRECT
  ADDRESS probe reply always goes through. `NetworkGameInfo` is in BattleTech.Common (not referenced): read by name.
- Corner icons in battle (MOD7-T59): `CornerIcons.Area` sits under `CombatHUDRetreatEscMenu`'s Retreat/Escape/Menu
  buttons (their screen rect, right-aligned), off the screen edge that scrolls the camera.
- Portrait names (MOD7-T60): `OwnerColorPatch` notes each lance portrait's screen rect (`CornerIcons.ScreenRect` of its
  Frame) and owner; `PortraitNames.Draw` (from `CornerMenu.OnGUI`) writes the owner's name above it in their seat colour (below overlapped the quick slot bar).
- SKIP MANUAL (MOD7-T62): `SkipManual` (PlayerPrefs, else mod.json `SkipManual`, true) keeps the MANUAL shut at the
  main menu (`CoopManual.TickMainMenu`); OPEN MANUAL still opens it.
- Mid-battle join deadlock (played 2026-12-12 20:22-20:37, MOD7-T58): P2 joined a loaded battle save (`client-connected
  rejoin=True`, `rejoin-queued`, `rejoin-wait-clean`); the host moved M1 and M2, UCU held the host's relays for the
  joiner (`[165] held-for-rejoin`, `RelayHoldFor`: messages only, not activations), but no `rejoin-sent` ever came and
  the host could not select M3/M4 (owned by P2 in `CoopUnitMap`). UCU's TurnDirector rows aren't in the log, so
  `WaitingRoom.LogRejoinGates` now logs PumpRejoins' checks every 2 s while someone waits (transition, order active,
  deferred / pending activation, `RejoinStackClean`, `RejoinHold`, the slot owners). Read them on the next attempt.
- Drop-in timing (MOD7-T58, tried and reverted 2026-12-12): sending the joiner the battle mid-phase (a transpiler on
  `PumpRejoins` treating an idle board as `HasDeferredActivation`) got them in at once, but the battle then stalled:
  UCU's `CMPHostLoadHold` only holds a *pending* activation ("rejoin-host-hold|skipped|next=False"), the guest loaded a
  team mid-activation without its `TeamActivationSequence`, never answered the stats compares, and
  `SynchronizedTurnDirectorTurnActorActivateMessage` went stale. Re-sending the activation isn't safe either (the host
  would have two sequences; completing it early hands the enemy an activation). So a joiner comes in at UCU's boundary:
  while anyone is queued `RejoinHold` defers every new activation, so that is the end of the Mech acting now, or at once
  at a round or phase start. A postfix on the getter never fired: the one-line getter is inlined by the JIT.
- A save made at a mission's start ("Auto: <mission>", SaveReason COMBAT_SIM_STORY_MISSION_RESTART; the deploy screen
  with BEGIN MISSION) loads through `LoadTransitioning.BeginCombatRestart` -> `GameInstance.LaunchContract`: no
  `SimGameState.StartContract`, no `Contract.Accept`, no `TryResumeFromSave`. So nothing hosted and the battle wasn't
  co-op (played 2026-12-12 on "Three Years Later": PARTY Hosted=False; once hosting, the Local Network row's Join Game
  stayed grey: `GameBrowser.RefreshJoinGameButton` needs `IsJoinable`). `HostBeforeRestartedContractPatch` (prefix on
  `LaunchContract(Contract, string)`) hosts, then publishes `ReportContractAcceptedMessage` as `Contract.Accept` does,
  so `NetworkGameInstance.OnReportContractAccepted` marks the contract running and `BeginCoopContract` makes it co-op.
- Leaving a battle by LOAD (MOD7-T63, played 2026-12-13): the host's Esc > LOAD of a ship save from a co-op battle ends
  it through `CampaignSessionHost.NotifyCombatEnded(false)` ("combat-ended-unresolved"), which never sets UCU's
  `returnPending`; only `NotifyContractResolved` / `NotifyArgoHeld` do. The guest applied the ship snapshot
  (`applied ... travel=ux-detached`) and stayed on the battle screen. `GuestsFollowHostOutOfBattlePatch` (postfix
  `NotifyCombatEnded`) sets `returnPending` and `MarkDirty()` once the host's ship is up
  (`CoopRules.GuestsHomeAfterUnresolvedBattle`), so the next snapshot carries `cmp8|return|` and the guest runs
  `ReturnToArgo` (verified: return-requested, return-unload, return-attach, both on the ship, then travelled together).
- `Invite.Tick` runs each per-frame step on its own (MOD7-T63): a step that throws is stopped and logged, the rest go on
  (before, one throw stopped all of them, the held mission-start launch included).
