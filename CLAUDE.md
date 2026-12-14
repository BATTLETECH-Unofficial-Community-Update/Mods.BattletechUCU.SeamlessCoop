# Mods.BattletechUCU.SeamlessCoop (UCU edition)

The co-op party for BATTLETECH UCU's Campaign and Career, cut for UCU's official mods (Sam, 2026-12-13: "pull out the
'seamless experience' piece (make getting people into your session a standalone event that carries through with
whatever you're doing) but we still want to respect permission grants"; no change to skipping videos or popups).

- Code: `src\Main.cs` (ModTek entry), `src\Coop\CoopCore.cs` (start-up, `ModSettings`, `CoopModes`),
  `src\Coop\CoopRules.cs` (every decision and text, pure and tested), `src\Coop\Patches\` (Harmony patches, PLAYERS),
  `tests\` (NUnit: rules, every patch target against UCU's DLL, the package). `NOTES.md` maps the UCU code the patches
  touch: **read it before changing a patch.**
- The csproj imports BattletechUCU Shared's `build\Mod.targets` (Shared must be beside this folder; build.ps1 clones it): Shared's `src\Common` is compiled into this DLL (there is no Shared DLL). Shared's rules (version, dist, decompiling, Common) apply here too: read its CLAUDE.md. Changing `src\Common` or the build needs `/crossrepo` for Shared.
- Name, version and dist (owner, 2026-12-12, MOD7-T47): `Mods.BattletechUCU.SeamlessCoop` for repo, DLL, log; the UCU release stays in `TARGET_VERSION.txt` (first line) and mod.json Version; the **build** is the commit number (`CoopBuildNumber` in the csproj: commits so far, plus one while there are uncommitted changes outside `dist\`; v50 was the 50th commit, every commit one more). `dist\` holds only `Mods.BattletechUCU.SeamlessCoop.v<build>.zip`, holding one folder named with the mod's full name, `Mods.BattletechUCU.SeamlessCoop` (owner: "because the DLL shows that too"), with a `version.txt` (MOD7-T48: line 1 `v<build>`, line 2 the UCU release it was built for, so anyone can tell) (the csproj's `CoopPackage` replaces Shared's Package zip). Deploy (the csproj's own `Deploy` target, build.ps1, `/deploy`: all `tools\deploy.ps1`) installs into `<GameDir>\Mods\Mods.BattletechUCU.SeamlessCoop`, hands `imported\` and `modstate.json` from any other folder of the mod (`Mods.BattletechUCU.SeamlessCoop.<release>` from before v50, the short-lived `SeamlessCoop`, and `OldModFolders`: CampaignCoop, CareerCoop, SkirmishCoop and earlier names) to it, removes them, deletes its own folder and unzips the zip.
- **`/deploy` in this repo** (owner, 2026-12-12, MOD7-T46: "make it dist\ zip this and then put it in the Mods folder unzipped"; "deletes the old folder before it extracts"): `tools\deploy.ps1` (`.claude/commands/deploy.md`). Build, `dist\` zip, other folders of the mod removed, `Mods\Mods.BattletechUCU.SeamlessCoop` deleted, the zip extracted, `modstate.json` and `imported\` kept, every file checked against the zip. This, not the retired global `/deploy`. The game must be closed.
- Works alone and with any combination of BattletechUCU mods (no references, no DependsOn).

## Rules
- **Single-player is UCU's own.** Nothing hosts until `Party.Formed` (a friend waits in the host lobby or has connected
  this run). No change to intros, popups, saves or the MULTIPLAYER button.
- **Grants are the host's.** A new player gets UCU's default (none). The host sets grants in PLAYERS (GRANTS, also for a
  friend still waiting) or UCU's MULTIPLAYER panel; `Party` keeps them outside the save (`party.tsv`, by Steam id) and
  applies them on connect. Never grant on the host's behalf.
- **Invited players join without a prompt** (Sam, 2026-12-14): a member of the host's Steam lobby, a party entry, or UCU
  always-allow (`Party.Admitted`). Anyone else gets UCU's own approval.
- **Mechs are UCU's OWNER popup's.** A mid-battle joiner observes until the next drop; the mod deals no slots.
- **Both UCU lines build from this source:** Shared's `build\Mod.targets` builds net472 against a 2.x (Mono) install
  and net10.0 against a 3.x (CoreCLR) install. Run the tests against both before landing.
- Decisions and texts go in `CoopRules` with a test; a patch only reads and writes game state. Nothing co-op goes into
  a save. Mouse only. Say "Mech", never "'Mech". Skirmish is UCU's.
