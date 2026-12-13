---
description: SeamlessCoop - build the dist\ zip, delete the mod's folder in the game's Mods folder, and unzip the zip there.
allowed-tools: Bash, PowerShell
---

In this repo `/deploy` installs the mod from its own zip (owner, 2026-12-12, MOD7-T46). Run:

    powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1

It builds, writes `dist\Mods.BattletechUCU.SeamlessCoop.v<build>.v<UCU release>.zip` (the folder `Mods.BattletechUCU.SeamlessCoop` inside;
build = the commit number), removes every other folder of the mod (`Mods.BattletechUCU.SeamlessCoop.<release>` from
before v50, the short-lived `SeamlessCoop`, the mods it replaces), deletes `Mods\Mods.BattletechUCU.SeamlessCoop`, extracts the zip
into `Mods\` (keeping the player's `modstate.json` and `imported\`), and checks every installed file against the zip.
The game must be closed: if it is running the script stops; ask the user before closing it. Report the script's last line.
