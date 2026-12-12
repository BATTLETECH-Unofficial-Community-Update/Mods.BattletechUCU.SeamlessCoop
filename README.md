# Mods.BattletechUCU.SeamlessCoop

**Campaign, Career and Skirmish co-op for up to four players** in [BATTLETECH UCU](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU), played with the game's own saves. The host starts the game, up to three friends join from Steam, a new player is a **spectator** until the host gives them a Mech, and **the team stays together** through every load, mission and trip to the main menu.

Part of the **BattletechUCU** mods. SeamlessCoop is all of the co-op in one mod: **Campaign**, **Career** and **Skirmish** co-op (it replaces CampaignCoop, CareerCoop and SkirmishCoop). Each mode is on to start and can be switched off in COOP → OPTIONS → MODES (or with `CampaignCoop`, `CareerCoop`, `SkirmishCoop` in mod.json). **BattletechUCU BattleLog** adds a full battle log and names each player in it. The co-op code is this repo's (`src\Coop`); [BattletechUCU Shared](https://github.com/mindattic/Mods.BattletechUCU.Shared) supplies the build and the common code every BattletechUCU mod compiles in.

Requires BATTLETECH UCU installed with **Mod support** ticked (ModTek). Every player installs the same mods at the same version.

## Install

**Download the release:** [`Mods.BattletechUCU.SeamlessCoop.2.4.6-5B.zip`](https://github.com/mindattic/Mods.BattletechUCU.SeamlessCoop/raw/main/dist/Mods.BattletechUCU.SeamlessCoop.2.4.6-5B.zip) (also in [`dist/`](dist/); notes in `release/CHANGES.md`). Unzip it into `BATTLETECH-UCU\Mods\`, so you have:

```
BATTLETECH-UCU\Mods\Mods.BattletechUCU.SeamlessCoop.2.4.6-5B\Mods.BattletechUCU.SeamlessCoop.dll
BATTLETECH-UCU\Mods\Mods.BattletechUCU.SeamlessCoop.2.4.6-5B\mod.json
```

Remove the CampaignCoop, CareerCoop and SkirmishCoop folders if you had them (building with `build.ps1` does that for you): SeamlessCoop replaces all three, and they must not be installed with it.

**Or build it** (Windows, PowerShell, game closed): clone this repo and run `build.ps1` (`-GameDir "<your BATTLETECH-UCU folder>"` for another path). It clones BattletechUCU Shared beside this folder if it isn't there, builds against your UCU, writes `dist\`, and installs into `Mods\Mods.BattletechUCU.SeamlessCoop`. `test.ps1` also runs the tests.

Check it loaded: start UCU, then open `Mods\Mods.BattletechUCU.SeamlessCoop.2.4.6-5B\Mods.BattletechUCU.SeamlessCoop.log`. It should say `patches applied`.

## The team stays together

Invite your friends once, even from the main menu, and they stay in your game:
- **Load any save** (Campaign or Career, on the Argo/Leopard or mid-battle): everyone follows. A save from another campaign, or a switch from Campaign to Career, is loaded fresh on their games, not patched onto the old one.
- **Finish a mission:** everyone sees the same after-action screens and comes back to the ship with you.
- **Go back to the main menu:** the session stays open. Your friends are told you're choosing the next game and wait in the session; NEW or LOAD (Campaign or Career) brings them along.
- **Someone drops out:** in battle you get their Mechs until they're back. When they rejoin they keep their player number, colour and Mechs (seats last for as long as your game runs).

Players are numbered by when they first joined: **P1 is the host (blue), then P2 (orange), P3 (red) and P4 (green)**; each seat can pick another colour from a palette of ten in COOP → PLAYERS (the host any seat, a friend their own), never one another seat has. A 5th player can't join a full session.

The seats are what own Mechs: the host gives each seat one or more Mechs, and whoever sits in that seat controls them. **Nothing is put in the save** (owner's rule): saves are the game's own, written exactly as always, in any mode. The seats and their Mechs last until the game closes (through loads and missions); after starting the game again, the host assigns them again when the party has loaded in.

## Play

**Start from the main menu:** CAMPAIGN (or CAREER) → **COOP** (it replaces UCU's MULTIPLAYER button) opens COOP; NEW or LOAD in its bottom bar starts the game. In short: the host starts or loads (the party opens by itself); friends join through a Steam invite and take the next free **seat**; COOP → MECHS gives each lance Mech to a seat; a seat with no Mechs is a **spectator** (sees everything, commands nothing). HOW TO PLAY is also the first tab of the COOP window in game.

**Party, seats and Mechs.** The party has four seats, Players 1-4, one colour each (blue, orange, red, green to start; each can pick another). The host is Player 1; a friend takes the next free seat and keeps it if they drop out and come back. **Seats own Mechs, not people:** each lance Mech belongs to one seat, a seat can have any number of Mechs or none (spectator), and whoever sits in a seat commands its Mechs (an empty seat's Mechs are the host's until someone sits there). The host can move a friend to another seat (COOP → PLAYERS; they swap if it's taken) and give any Mech to any seat (COOP → MECHS), at any time: on the ship the lance screen follows at once, in battle a Mech changes hands between Mech turns, and the plan lasts until the game closes (never in the save). The top of COOP → PLAYERS always says what to do next, for the host (open the party, invite, give out Mechs) and for each friend (how to join, which seat they're in, what they command).


1. **Host:** load any Campaign or Career save (ship or battle, even one made single player). Hosting starts by itself: no MULTIPLAYER panel needed.
2. **Invite:** in Steam, right-click your friend → **Invite to Game**. This works at the main menu, on the Argo/Leopard and in battle.
   - Your friend accepts **from their main menu** (not from inside their own campaign). Their game opens Join Campaign by itself.
   - Your friend is in a game of their own when they accept? Their game asks once (**JOIN YOUR FRIEND?**, with a warning that unsaved progress is lost; NOT NOW lets them save first), then goes to the main menu and joins you by itself.
   - Invited before you loaded a save? Their game keeps trying for up to 5 minutes (`WaitForHostSeconds`) until you're hosting.
   - They're let in automatically (banned players excepted), and you see **"GunGreenEyes has connected."** When they leave you're told too, and in battle you get their Mechs back until they rejoin.
   - **In the middle of a mission too:** every battle you start while hosting can be joined, even if you launched it alone. Your friend is sent the battle and spectates until you give them a Mech (COOP → MECHS); it changes hands between two Mech turns. (A single chat line reminds you of this; no popup when you play alone.)
   - If your friend accepts while inside their own campaign, their game tells them to go to the main menu and accept again.
   - Also possible: **Esc → COOP → INVITE FRIEND** (Steam's invite list).
   - **No port forwarding, no VPN.** A Steam invite connects you through Steam's relay, whatever your routers. Only joining by IP address (Direct Address) needs an open port or a VPN such as Radmin, so don't use it. COOP → PLAYERS → INVITE shows the connection.
   - **Dropped?** If a friend's connection drops, their game rejoins you by itself from the main menu, trying for up to 5 minutes (`AutoRejoin`). Not when they leave or you remove them. Their game can't tell a drop from you closing the campaign, so if you closed it they wait there until you load a save again (STOP WAITING ends it). They keep their seat, colour and Mechs.
3. **Who controls what:** the host starts with every Mech; a new player is a **spectator** (sees everything, commands nothing) until the host gives their seat at least one in COOP → MECHS.
   - On the lance screen the owners follow that plan, set for you.
   - Joining mid-battle: the guest is sent the battle and spectates; a Mech the host gives them changes hands between two Mech turns.
   - Prefer the old fixed split (host 1-2, friend 3-4)? Set `NewPlayersSpectate` to `false`.
   - Portrait borders show it in each player's colour: **blue = P1 (host)**, **orange = P2**, **red = P3**, **green = P4** by default, or the colour each seat picked.
   - A popup explains all this at the start of each co-op battle.
   - **Battle log:** install the separate [BattleLog](https://github.com/mindattic/Mods.BattletechUCU.BattleLog) mod for a log of every shot, hit chance, hit location, damage and move. With both installed, it names the player commanding each Mech in their colour.
4. **On the ship (Argo/Leopard) your friend has every screen** you have: Mech Bay and Mech Lab, Store, Barracks and Hiring Hall, Engineering, Star Map, contracts and events, and in the Captain's Quarters the spending level, faction alliances and the company's heraldry. They're given all of it when they connect (`GuestFullAccess`), with no MULTIPLAYER checkboxes to tick. Their changes go through your game, so both games stay the same. The ship's exit menu works for them too (Save and Quit saves into their own folder).
   - **Your seat's Mechs and MechWarriors are yours to change:** once the host gives a Mech or MechWarrior to a seat (COOP → MECHS), only that seat's player may refit, repair, scrap, store or move it, or train, dismiss or customise them; anyone else, the host included, is refused with whose it is, and their Mech Lab opens it read-only. When nobody sits in the seat, the host may. The host can give it to another seat at any time.
   - **CHECKED OUT:** while someone has a Mech open in their Mech Lab or is training a MechWarrior, it is checked out to them: nobody else can change it, the PARTY panel shows it under their name ("CHECKED OUT: Atlas AS7-D"), and COOP → MECHS marks its row.
   - **One player per Mech** (Mechs no seat holds): the first of you to refit or repair a Mech has it. The other player can still look, but their Mech Lab opens it read-only, and repairing, scrapping, storing or moving it is refused with who has it (`OneEditorPerMech`). Each Mech is repaired by one player alone, so there's never a question of whose change counts. If that player leaves, the Mech is free again. To free every Mech after each mission instead, set `MechClaimsResetEachContract`.
   - Your friend may load a save too: they're asked to leave your campaign first (you keep playing), then it loads on their game alone.
   - Still yours: clicking through the after-action screens after a mission (your friend sees them and follows you back to the ship, so both games agree on the results).
5. **Save as usual** (Esc → Save), on the ship or in battle, host or guest. Saving always works in co-op, whatever the connection is doing (connected, still joining, or after a drop): the game's own rules for when still apply (in battle, at the start of a Mech's turn with nothing moving). Saves are the game's own, named and written exactly as the game does: the mod puts nothing in them. The game writes each save to a new file, so nothing is overwritten. The guest's saves go to their own save folder and never touch the host's.
6. **Resume:** the host loads any save, as in step 1. Esc → LOAD keeps the party: UCU would end the session first, the mod opens the load screen straight away and everyone follows the save you load. Any save also plays single player: just don't invite anyone. A friend who is connected stays connected when you load another save: their game gets the newly loaded campaign as soon as it's up.

### Skirmish with the party

On the ship, **COOP → PLAYERS → SKIRMISH** lists the skirmish maps; the host clicks LAUNCH (twice). Your lance (the last mission's Mechs and MechWarriors) fights a lance of stock Mechs of the same weights. It runs inside your loaded campaign, so friends join, drop and rejoin any time, as in a contract, and afterwards everyone is back on the ship. **Nothing in it changes the campaign:** no C-Bills, damage, injuries or XP. COOP → PLAYERS → TEAMS puts each seat on Team 1 or 2 (kept for the team battles still to come). The main menu's SKIRMISH is UCU's own; its multiplayer button reads PVP\COOP. Design: [docs/skirmish.md](docs/skirmish.md).

### The COOP menu (Esc → COOP, or click the players list)

COOP is one screen laid out like the game's Settings: tabs on the left, the chosen tab's sections on the right, « and CLOSE (or Esc) to leave. Buttons that can't be used right now are greyed out, not hidden. Risky buttons ask once more in place: the button turns into CONFIRM.

- **PLAYERS**: the four **seats** (colour, who sits there, away or open, and its Mechs or Spectator), with SEAT 2-4 buttons for the host to move a friend; KICK (out of the party; they can come back on a new invite) and BAN (kept out of this campaign; unblock in BLOCKED PLAYERS) for each friend, each asking first; INVITE FRIEND.
- **MECHS** is one page, **WHO PILOTS WHAT**: the four players (P1 is always the host) and what each has; then one row per Mech in the bay and per MechWarrior, each with one button showing whose it is (P1-P4, or NOBODY: anyone may work on it and the host pilots it). The host clicks it to give it to the next player; a friend clicks TAKE on a free one or GIVE BACK on their own. The lance follows: each lance slot goes to whoever has its Mech, else its MechWarrior. SHARE EVENLY deals the Mechs out to everyone here; CLEAR gives them all back to nobody. In battle the page lists the lance Mechs, and clicking a Mech's player hands it to the next one between Mech turns.
- **CHEATS**: REPAIR ALL (ship), WIN MISSION (battle; pays the maximum).
- **OPTIONS**: MODES (Campaign, Career and Skirmish co-op on or off, kept for next time), IMPERSONATE PLAYER, ACTING AS P1-P4, the players list on/off, the version.
- **SELF TEST**: RUN SELF TEST checks inside the running game that co-op works: hooks in place, hosting, Steam lobby, COOP replacing MULTIPLAYER, the friend's ship access, one player per Mech and per MechWarrior (with Impersonate Player as the second player), UCU's own check-outs and story sharing, the lance split (each Mech to each of the four players), four players seated, seats kept when someone leaves and comes back, and that the party came back to the ship together after a mission. Run it on the ship and again in battle; results also go to the mod log. Only a real friend joining over Steam can't be checked alone.


While you play co-op, the **PARTY** panel lists the players: each one's colour, name, Mechs and what they have checked out right now (on the ship, in battle and at the main menu while the party waits there, for everyone), with **COOP** under it to open this menu (`ShowPlayersOverlay`). It works like BattleLog's window: transparent until you point at it, then a white outline and a header. Drag the header to move it (it snaps to the edges and corners), click the corner arrow to send it to the next corner, click – to collapse it to a small **PARTY** tab (click the tab to open it again). The main menu, the ship and battle each remember their own place. At the main menu COOP also opens from CAMPAIGN or CAREER → COOP, with HOW TO PLAY, PLAYERS (the party and its seats, which the host can rearrange there), MECHS and OPTIONS.

The first page sums up the players and the lance (each Mech's pilot and Mech, with a box in the colour of the player who controls it; on the ship, who gets each slot in the next contract). Its buttons are tabs, and every tab has **BACK**:

- **PLAYERS:** everyone connected, host first, each with a colour box and their Mechs.
  - **INVITE FRIEND** (host): Steam's invite list.
- **MECHS:** who has which Mech. For the host, one button per Mech, marked with the colour of the player who controls it. On the Argo/Leopard each click gives that lance slot to the next player for the next contract (default: every Mech the host's, new players spectate; the lance screen and your friend's menu follow at once). In battle each click hands the Mech over; its row and portrait border change colour. Your friend sees the list.
- **CHEATS:**
  - **REPAIR ALL** (on the ship; host, or your friend with full access): asks first, then every Mech in the Mech Bay is fully repaired (structure, armour, components) at once and for free. Repairs already queued stay queued.
  - In battle (in co-op the host only), **WIN MISSION:** asks first, then completes every objective (primary and secondary) and wins the mission at the most the contract can pay: 100% of the C-Bills, salvage share and reputation. The after-action screens follow as normal. Your friend's game follows yours back to the ship.
- **OPTIONS** (host): **IMPERSONATE PLAYER: ON/OFF**, the solo test (below), for this game session. With it on, **ACTING AS P1-P4** chooses whose your refits, repairs, training and (in battle) orders count as, so you can try everything alone.

### No keys to learn

Everything is done with the mouse. The PARTY panel (on screen whenever two players are in the game) moves, snaps to a corner and collapses by mouse, as above. Under the list, **COOP** opens the COOP window; in the solo test's battles, **PLAY AS Pn** switches to the next pretend player (P1 → P2 → P3 → P4 → P1). Hand-overs, WIN MISSION and everything else are buttons in the COOP window.

## Settings (`mod.json` → `Settings`)

| Setting | Default | What it does |
|---|---|---|
| `FixedLanceSplit` | `true` | Owners on the lance screen follow the host's plan (COOP → MECHS) with no clicks, for every player (a Mech planned for someone who isn't here is the host's) |
| `MaxPlayers` | `4` | Players per session, the host included (2-4; UCU's limit is 4) |
| `FollowHostAcrossSaves` | `true` | When the host loads another campaign or switches between Campaign and Career, everyone's game loads it fresh |
| `MirrorCrewChats` | `true` | One-on-one crew chats on the host's ship reach every guest, like story conversations |
| `ShowPartnerChanges` | `true` | Ship toasts tell you what another player changed ("GunGreenEyes refit Blackjack.", "Gideonkain hired Medusa.") |
| `WinTakesAllSalvage` | `true` | WIN MISSION first takes out every enemy pilot, so every enemy Mech is fully salvageable |
| `NewPlayersSpectate` | `true` | A new player has no Mechs until the host gives them one. `false`: the fixed split, host 1-2 and friend 3-4 |
| `BattleSavesAreCoop` | `true` | Any battle save reopens co-op when loaded: the host plays at once, and whoever joins spectates until given a Mech |
| `GuestCanSave` | `true` | Saving works in co-op for everyone, on the ship and in battle, into each player's own save folder (UCU allows only the host, and nobody while joining or after a drop) |
| `ImpersonatePlayer` | `false` | Solo test: while hosting with nobody connected, pretend Players 2-4 take part as spectators (give them Mechs in COOP → MECHS), and you switch between playing each of them |
| `ImpersonatedPlayers` | `3` | With `ImpersonatePlayer`: how many pretend players (1-3) |
| `ShowOwnerColors` | `true` | Colour portrait borders by owner: each seat's colour (P1 blue, P2 orange, P3 red, P4 green by default; pick in COOP → PLAYERS) |
| `ShowCoopHelp` | `true` | Explain co-op in a popup at the start of each co-op or solo-test battle |
| `AutoHost` | `true` | Loading a save starts hosting, so Steam's Invite to Game works without the MULTIPLAYER panel |
| `InviteFromMainMenu` | `true` | Invite to Game works at the main menu too; the friend waits until you load a save |
| `AutoAcceptJoins` | `true` | Let in anyone who joins (banned players excepted) without approving them in MULTIPLAYER |
| `WaitForHostSeconds` | `300` | Guest: how long to keep trying a host who hasn't loaded a save yet (or, with `AutoRejoin`, who dropped) |
| `AutoRejoin` | `true` | Guest: when the connection to a Steam host drops, rejoin them by itself from the main menu |
| `HostedBattlesAreCoop` | `true` | A battle you launch while hosting with nobody connected is a co-op battle, so friends can join mid-battle (UCU would refuse until it ends). Every hosted battle accepts friends who weren't there at launch, up to four players |
| `ShowCoopMenu` | `true` | The COOP button in the Esc menu |
| `HideMultiplayerButton` | `true` | Hide UCU's MULTIPLAYER buttons for Campaign and Career (Esc menu, main menu > CAMPAIGN and > CAREER): COOP replaces them |
| `GuestWatchesConversations` | `true` | Every guest sees conversations (the host's choices play on their screen) but only the host picks answers |
| `WinMissionMaxRewards` | `true` | WIN MISSION pays 100% C-Bills, salvage share and reputation |
| `PlayersOverlayLeftPercent` / `PlayersOverlayTopPercent` | `1` / `50` | Where the PARTY panel starts, in percent of the screen (100 = flush right/bottom; drag it in game) |
| `ShowPlayersOverlay` | `true` | In co-op, the PARTY panel lists the players (colour, name, Mechs); move it, send it to a corner or collapse it; COOP under it opens the menu |
| `GuestFullAccess` | `true` | Your friend gets every ship screen (Mech Bay, Store, Barracks, Engineering, Star Map, contracts, events) when they connect. Off = UCU's MULTIPLAYER checkboxes decide |
| `OneEditorPerMech` | `true` | On the ship, the first player to refit or repair a Mech has it while they're in the session; the other can't change it |
| `MechClaimsResetEachContract` | `false` | With `OneEditorPerMech`: free every Mech when a contract starts |


## Test alone

Turn on **Esc → COOP → OPTIONS → IMPERSONATE PLAYER** (or set `"ImpersonatePlayer": true` to have it on from the start) and take a contract.

You get three pretend players, **Player 2, 3 and 4 (impersonated)**, who start as spectators just like real friends.

- **On the ship:** COOP → MECHS gives each Mech to any of the four players. OPTIONS → ACTING AS picks whose work your clicks count as: refit a Mech as P2, switch to P3 and try to change it (refused: checked out), and the same for training a MechWarrior.
- **Lance screen:** the OWNER buttons follow the plan, e.g. **you, Player 2 (impersonated), Player 3 (impersonated), Player 4 (impersonated)**.
- **In battle:** a popup explains the controls. You start as **P1**. The other players' Mechs are dimmed with their names on the portraits and can't be selected, just as your friends' Mechs look in a real co-op battle. Click **PLAY AS P2** under the players list to become Player 2, again for Player 3, and so on round to Player 1, as often as you like within a turn. If nothing is selectable, the units left in this phase belong to another player: switch. COOP → MECHS hands a Mech to any pretend player; the border colours follow.
- **Saves:** the game's own, untouched by the mod; they load like any save.

The battle itself is still single player, so this tests control and saving, not the network. Turn IMPERSONATE PLAYER off before playing with a friend (a real friend replaces the impersonated one anyway).

## Staying up to date with UCU

Every BattletechUCU mod is built for one UCU release at a time (`TARGET_VERSION.txt`). On the owner's PC a nightly job keeps all of them there and installed, with no one at the keyboard (BattletechUCU Shared, `tools\ucu-watch.ps1`): when UCU releases, it updates UCU, moves every mod to the new release, builds and tests them, and if nothing had to change commits the new `dist\` zips, pushes them and installs them in the game. When code has to change, Claude Code ports the mods on branch `auto/ucu-<release>` and opens pull requests; once merged, the next night installs them. Details in Shared's README.

## Problems

Send `Mods.BattletechUCU.SeamlessCoop.log` (in the mod's folder) and `Player.log` (`%USERPROFILE%\AppData\LocalLow\BTUCU\BattleTechUCU\Player.log`).

## Status

v2.4.6-5B, for up to four players (built and checked against UCU 2.4.6-5B's code; not yet played start to finish with real friends). 2.4.5-5B fixes a guest's conversation stopping at the first choice the host made, saving being refused in co-op, the host's LOAD ending the party, and friends invited after a mission launched being refused; a dropped friend now rejoins by itself. Loading a battle save as co-op hung on a black screen in v3; v2.4.3-5B fixes that, gives your friend every ship screen (also spending, alliances and heraldry), and keeps each Mech to one editor. It has not been played in-game yet. What is proven automatically (`.\test.ps1`, NUnit):
- **The rules:**
  - New players spectate until given a Mech; with `NewPlayersSpectate` off, the host gets Mechs 1-2 and the guest 3-4, for any lance size and any previous owners.
  - Any battle save opens co-op. The host owns every Mech until the others join; each then gets the Mechs planned for their seat (none: they spectate). Never the host or a banned player, and at most three others.
  - Four players (`FourPlayerTests`): seats in join order, kept when a player leaves and comes back, a 5th player has none; each slot goes to its planned seat or to the host when that seat is empty; battle-save owners rewritten by seat; the plan and the seats travel to the guests; PLAY AS cycles all four; the team follows the host to another campaign or to Career, and is told once while the host is at the main menu.
  - The HOW TO PLAY introduction covers starting, the team, Mechs, spectators, the ship, saving and cheats, and names no keys.
  - Auto-host happens in exactly one state (every combination is tested); joins are accepted unless banned; a friend waits for a host at the main menu for `WaitForHostSeconds`, then gives up.
  - The player list: host first, then Players 2-4 in seat order, each once; players who left aren't listed; the impersonated players only when alone.
  - Colours (a palette of ten in one style, P1-P4 starting blue #409FFF, orange #FF9F40, red #FF4040, green #40FF40; a seat never takes another seat's colour), lance rows, unique button labels, and who a clicked Mech goes to.
  - Every control is a click: no help text names a key.
  - One trainer per MechWarrior: check-out, check-in, and a player who left holds nothing.
  - The popup text fits the host, the guest and the solo test. Action-feed wording.
  - Your friend is granted every ship permission UCU has for a guest, never the host's own. The first player to work on a Mech keeps it, the other is refused, and a player who left no longer holds anything. Your friend's spending, alliance and heraldry requests survive UCU's request channel intact.
- **Steam Invite to Game, step by step, in UCU's own code** (`InviteFlowTests`): every session opens a friends-only Steam lobby whose rich presence is what Invite to Game sends; the friend's game joins it, reads the host's SteamID and probes the host from Join Campaign; an open lobby doesn't stop a friend accepting; the host's join gate reaches the mod's auto-accept; the connected friend is in UCU's roster (which leaves out the host and keeps players who left, so the menu fixes both); a probe that gets no answer ends in the method the mod turns into a retry.
- **Joining a battle the host started alone** (`Step6`): UCU makes a battle co-op only with a guest connected at launch; with the mod's widening, `BeginCoopContract` needs only the host, gives the host every slot, UCU writes the co-op record, and a player connecting during a co-op battle is treated as a rejoin and sent the battle.
- **UCU's own code, run** (`UcuRuntimeTests`, UCU's DLL loaded and called): the lance split and a Mech handed over arrive in the guest's game the way UCU sends them; an absent Player 2's Mechs go to the host; the co-op record the mod writes for any battle save is one UCU's reload accepts; the join gate's Accept lets a waiting friend in and keeps a denied one out; a game without the mod ignores the mod's messages.
- **The mod's host-to-guest messages** (colours, version check) ride UCU's campaign channel, and a guest's UCU ignores payloads it doesn't know. Encoding round-trips, bad entries are dropped.
- **That every patch attaches to UCU:** every patched method (also those found by name), every parameter name and type, and every private or Unity-typed member the mod reaches by reflection. A mismatch compiles fine but makes the patch silently do nothing, so after a UCU update run `.\test.ps1` first.
- **The package:** every `mod.json` setting is a real setting with the code's default; versions agree; the DLL needs only the game's code, Harmony and .NET; the zip in `dist/` holds this build.

Not proven: real network play (Steam itself can't run in a test), what the game draws on screen (the menu layout), and how long a mid-battle join takes in practice. `TARGET_VERSION.txt` says which UCU it was checked against.

This is a fan-made mod, not affiliated with Harebrained Schemes, Paradox Interactive or the UCU team.

## NexusMods

The NexusMods page is in [`nexus/`](nexus/): `summary.txt` (the short summary) and `description.bbcode` (the page). Requirement: BATTLETECH UCU 2.4.6-5B with Mod support.
