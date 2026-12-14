# Mods.BattletechUCU.SeamlessCoop (UCU edition)

Co-op party for [BATTLETECH UCU](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU)'s Campaign and Career, by [mindattic](https://github.com/mindattic) ([original](https://github.com/mindattic/Mods.BattletechUCU.SeamlessCoop)), prepared for UCU's official mods. [MIT license](LICENSE).

**The party.** Getting friends into your game is its own step, and the party then follows you through whatever you do:
- Invite friends with Steam's **Invite to Game**, at the main menu or in a game. At the main menu they wait until you load a save.
- They follow you through every save you load, from the ship or mid-battle, and back to the main menu.
- A friend whose connection drops rejoins by themselves.
- A friend can join a battle already under way. They watch until the next drop, when UCU's OWNER popup on the lance screen gives them Mechs.

**Nothing changes until a friend joins.** Hosting starts only once a friend waits in your lobby or has connected this session, so single-player play, intros, popups and saves are UCU's own.

**Permissions stay yours.** A friend you invited gets in without an approval prompt. Anyone else (a Direct Address join from someone not in your Steam lobby) goes through UCU's own approval. What each friend may do on the ship is set with **GRANTS** in PLAYERS, also before they join (at the main menu, while they wait), or in UCU's MULTIPLAYER panel. Grants follow each friend from save to save. They are kept in `<persistent data>/SeamlessCoop/party.tsv`, outside the save. A friend with no grant gets UCU's default: the battle map only.

Every player needs the same Mods folder (the same mods at the same version), or UCU refuses the join with "WRONG GAME VERSION OR CONTENT".

## On screen

One icon in the upper-right corner, hidden until the mouse is there (in battle, just under the game's menu buttons): **PLAYERS**. It lists the party: players in their colours with Steam ids, friends waiting for a save, who is rejoining. The host has **GRANTS** and **KICK** on each friend, **STEAM INVITE** and **YOUR ADDRESS** (copies your Steam id for a friend's Direct Address). A friend waiting for you has **STOP WAITING**.

## Install

To build it (Windows, game closed): clone this repo beside [BattletechUCU Shared](https://github.com/BATTLETECH-Unofficial-Community-Update/Mods.BattletechUCU.Shared) and run `build.ps1 -GameDir "<your BATTLETECH-UCU folder>"`. One source builds for both UCU lines: against a UCU 2.x (Unity 6, Mono) install it builds net472, against a UCU 3.x (Unity 7, CoreCLR) install, which has `Managed\Assembly-CSharp.dll` beside `BattleTech.exe`, it builds net10.0. `test.ps1` runs the tests.

Check it loaded: `Mods\Mods.BattletechUCU.SeamlessCoop\Mods.BattletechUCU.SeamlessCoop.log` says `patches applied`.

## Settings (`mod.json` → `Settings`)

| Setting | Default | What it does |
|---|---|---|
| `CampaignCoop` | `true` | Campaign co-op |
| `CareerCoop` | `true` | Career co-op |
| `BattleSavesAreCoop` | `true` | With a party, a battle save the host loads reopens co-op, so the party can join it |
| `MaxPlayers` | `4` | Players per session, the host included (2-4; UCU's limit is 4) |
| `FollowHostAcrossSaves` | `true` | When the host loads another campaign or switches between Campaign and Career, everyone's game loads it fresh |
| `AutoHost` | `true` | With a party, loading a save starts hosting, so the party follows |
| `InviteFromMainMenu` | `true` | The Steam lobby opens at the main menu, so friends can be invited before a save is loaded |
| `AutoAcceptJoins` | `true` | Invited or already admitted players are let in without asking; anyone else gets UCU's approval |
| `WaitForHostSeconds` | `300` | Guest: how long to keep trying a host who hasn't loaded a save yet, or who dropped |
| `AutoRejoin` | `true` | Guest: when the connection to a Steam host drops, rejoin by itself |
| `HostedBattlesAreCoop` | `true` | With a party, a battle launched while hosting can be joined mid-battle |
| `ShowPlayersOverlay` | `true` | The corner icon and PLAYERS |

## Extending the mod

Read `NOTES.md` first (the UCU types, private fields and methods the mod touches), then the summary at the top of the file you change.

- `src\Coop\CoopRules.cs`: every decision and text, pure C# with tests (`tests\Coop`). A patch only reads and writes game state and calls it.
- `src\Coop\Patches\`: the Harmony patches and PLAYERS. `Party.cs` is the party and its grants.
- `tests\Game\PatchTargetTests.cs`: every patch target, parameter and private member checked against UCU's DLL. Add a new patch's name to `TheModHasTheExpectedPatches`.
- Nothing co-op goes into a save. Mouse only. Say "Mech", never "'Mech".

## Problems

**"WRONG GAME VERSION OR CONTENT ... Game data mismatch (def hash)"** when a friend joins: your two games load different game data. Make both `BATTLETECH-UCU\Mods` folders the same (the same UCU release, the same mods at the same version), restart both games and invite again.

Anything else: send `Mods.BattletechUCU.SeamlessCoop.log`, `Mods\.modtek\battletech_log.txt` and `Player.log`.

## Versions

### UCU edition

- **2026-12-14:** invited friends join without an approval prompt; GRANTS in PLAYERS, also for a friend still waiting at the main menu; grants kept by Steam id.
- **2026-12-13:** cut to the party for UCU's official mods. Removed: skip intros, the manual popups, the battle log and chat, the cheats, the settings page, guest full access, guest saving and ship requests, conversation mirroring, change notices, owner colours, the automatic lance deal, hiding the MULTIPLAYER button, the shop-ammo change and the one-PC test rig. Hosting waits for a party; grants follow the party. Builds for UCU 2.x (Mono) and 3.x (CoreCLR).

### 2.4.8-5B

- **v68** (2026-12-13): the README, the web page and the NexusMods page brought up to date, with the MIT license (added in v67) and what to do about "WRONG GAME VERSION OR CONTENT". Same code as v66.
- **v66** (2026-12-13): built for UCU 2.4.8-5B. UCU changed only `BattleTech.exe` (Steam connects before the graphics, so the overlay works); every game DLL is byte-equal to 2.4.7-5B's, so no patch had to change. A friend dropping in mid-mission was played again on 2.4.8-5B.

### 2.4.7-5B (v50-v65)

- **v65** (2026-12-13): friends follow the host to the ship when the host loads a ship save in the middle of a battle (they stayed on the battle screen before), and one co-op piece failing no longer switches all the others off.
- **v58-v64** (2026-12-12 to 2026-12-13): a save made at a mission's start hosts and can be joined; the host sees on screen who is joining the battle; SKIP MANUAL (on for now: no MANUAL popups at the main menu, the in-battle help is a chat line); seat colours P1 sky blue, P2 orange, P3 purple, P4 green, each Mech's player named above its portrait; in battle the corner icons sit below the game's retreat and menu buttons; the Local Network list shows each host once.
- **v50-v57** (2026-12-12): builds numbered by commit, the zip with its `version.txt`; the chat icon in the corner, the LOG's frame invisible until pointed at; the MANUAL with BACK, NEXT and CLOSE.
- **Build 3** (2026-12-12)
  - One look, out of the way: the chat icon, the players icon and the cog sit side by side in the upper-right corner, hidden until the mouse is in their 64x20 px area; the chat icon turns the LOG on and off, each opens its window in the middle of the screen (PLAYERS and SEAMLESS COOP share one), its icon again closes it. Nothing is added to the main menu.
  - The LOG: off until the chat icon turns it on, never opens by itself, no icon or title bar, see-through; pointed at, a 50% background, a grip (move), an X (off) and edges (size). Every kind of line shows.
  - PLAYERS: a monospace font; dragging a slot shows a line where it lands; STEAM INVITE and YOUR ADDRESS on every screen.
  - SEAMLESS COOP: OPEN MANUAL, TEXT SIZE, SKIP INTROS; the host's CHEATS, three a row, one click each: REPAIR ALL; KILL ON HIT (a switch: every enemy a players' Mech hits loses its head and pilot), WIN MISSION, RESTOCK ALL AMMO. Each battle cheat runs on every player's game.
  - The MANUAL rewritten; every page titled "Seamless Coop v2.4.7-5B".
  - Fixed: a friend loading the host's battle no longer opens a second co-op session of their own (their Mechs came back to them after a rejoin only after this); clicks on the settings no longer reach the game's buttons under them; popups from the settings no longer open hidden behind them.
  - Removed: the Settings-menu tab, the main-menu buttons, the log's kind and opacity switches, and code for features never finished (check-outs, seat gear, ship Skirmish, the COOP window).
- **Build 2** (2026-12-12, `f7097a9`): played with two and four players: everyone watches conversations and ship events, a PARTY tab on the lance screen, log lines for Impersonate and gear.
- **Build 1** (2026-12-11, `3a0cd66`): UCU 2.4.7-5B.

### 2.4.6-5B (16 builds, 2026-12-11)

- CampaignCoop, CareerCoop and SkirmishCoop merged into SeamlessCoop; the co-op code moved here from Shared.
- Saves stay the game's own; players are P1-P4 with their own colours; zip and game folder named by the repo and the UCU release.
- KICK in PLAYERS; hosting asks for a callsign; text shrinks to fit instead of scrolling.
- Since removed: check-outs and seat gear, F1-F4 player switching, Skirmish from the ship, BAN.

### 2.4.5-5B (17 builds, 2026-12-10)

- CampaignCoop on its own, then with Shared: Steam invites without the overlay, a friend's dropped game rejoining by itself, the game's look for everything the mod draws, the BATTLETECH UCU NEWS pages (since replaced by the MANUAL), the README and the NexusMods page.

### Before 2.4.5-5B (2 builds, 2026-12-10)

- CampaignCoop: Campaign co-op on MechCommander Shared, then renamed Mods.BattletechUCU.CampaignCoop.

This is a fan-made mod, not affiliated with Harebrained Schemes, Paradox Interactive or the UCU team.

## License

[MIT](LICENSE), © 2026 MindAttic LLC. BATTLETECH and its content belong to their owners; this license covers only this mod's own code and text.
