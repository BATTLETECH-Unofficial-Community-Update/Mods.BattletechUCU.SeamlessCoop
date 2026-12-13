# /deploy for SeamlessCoop (owner, 2026-12-12, MOD7-T46: "make it dist\ zip this and then put it in the Mods folder
# unzipped"; "make sure it deletes the old folder before it extracts the new folder"; "so there is no possibility of
# conflict"). The game gets exactly what dist\ holds, and nothing left over from an earlier build.
#
#   1. Builds the mod (Release; skipped with -NoBuild, as the csproj's Deploy target calls it). The csproj's CoopPackage
#      writes dist\Mods.BattletechUCU.SeamlessCoop.v<build>.v<UCU release>.zip holding the folder Mods.BattletechUCU.SeamlessCoop (MOD7-T47).
#   2. Every other folder of this mod in Mods\ (Mods.BattletechUCU.SeamlessCoop.<release> from before MOD7-T47, and the
#      old mods it replaces and the short-lived SeamlessCoop folder: OldModFolders in the csproj) hands its player data to the new folder and is removed (Shared's
#      adopt-mod-folders.ps1).
#   3. Mods\Mods.BattletechUCU.SeamlessCoop is deleted, then the zip is extracted into Mods\. The player's own data in it is put back:
#      modstate.json (ModTek's on/off for the mod) and imported\.
#   4. Checks the installed files are byte for byte the zip's.
#
# The game must be closed (it holds the DLL open). Run:  powershell -File tools\deploy.ps1 [-GameDir <UCU folder>] [-NoBuild]
param([string]$GameDir = 'D:\Games\Steam\steamapps\common\BATTLETECH-UCU', [switch]$NoBuild)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$proj = Join-Path $repo 'Mods.BattletechUCU.SeamlessCoop.csproj'
[xml]$xml = Get-Content -LiteralPath $proj
$modName = @($xml.Project.PropertyGroup.ModName | Where-Object { $_ })[0]
$oldNames = @(@($xml.Project.PropertyGroup.OldModFolders | Where-Object { $_ })[0] -split ';' | Where-Object { $_ })
$folder = $modName # the folder is always the mod's name, as its DLL (owner, 2026-12-12)
$mods = Join-Path $GameDir 'Mods'
$target = Join-Path $mods $folder

if (Get-Process BattleTech -ErrorAction SilentlyContinue) { Write-Host 'BattleTech is running: close the game first (it holds the mod DLL open).' -ForegroundColor Red; exit 1 }
if (-not (Test-Path -LiteralPath $mods)) { Write-Host "No Mods folder at $mods" -ForegroundColor Red; exit 1 }

if ($NoBuild) { Write-Host '1. Built already (-NoBuild)' }
else {
    Write-Host "1. Building $modName"
    & dotnet build $proj -c Release -nologo -v q -p:GameDir="$GameDir"
    if ($LASTEXITCODE -ne 0) { Write-Host 'Build failed: nothing installed.' -ForegroundColor Red; exit 1 }
}
$zips = @(Get-ChildItem -LiteralPath (Join-Path $repo 'dist') -Filter "$modName.v*.zip")
if ($zips.Count -ne 1) { Write-Host "dist\ should hold exactly one $modName.v<build>.v<UCU release>.zip; it holds $($zips.Count)" -ForegroundColor Red; exit 1 }
$zip = $zips[0].FullName
Write-Host "   $zip"

Write-Host '2. Other folders of this mod'
$adopt = Join-Path $repo '..\Mods.BattletechUCU.Shared\tools\adopt-mod-folders.ps1'
foreach ($name in @($oldNames) + $modName) { & $adopt -ModsDir $mods -ModName $name -Keep $folder }

Write-Host "3. Replacing $target"
$stash = Join-Path ([IO.Path]::GetTempPath()) ("seamlesscoop-deploy-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $stash | Out-Null
try {
    foreach ($item in 'modstate.json', 'imported') {
        $p = Join-Path $target $item
        if (Test-Path -LiteralPath $p) { Move-Item -LiteralPath $p -Destination (Join-Path $stash $item); Write-Host "   kept $item" }
    }
    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force; Write-Host '   old folder deleted' }
    Expand-Archive -LiteralPath $zip -DestinationPath $mods -Force
    if (-not (Test-Path -LiteralPath $target)) { throw "the zip did not hold the folder $folder" }
    Write-Host '   zip extracted'
}
finally {
    foreach ($item in Get-ChildItem -LiteralPath $stash -Force) {
        New-Item -ItemType Directory -Force $target | Out-Null
        Move-Item -LiteralPath $item.FullName -Destination (Join-Path $target $item.Name) -Force
    }
    Remove-Item -LiteralPath $stash -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host '4. Checking'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
$bad = 0
try {
    foreach ($entry in $archive.Entries | Where-Object { $_.Name }) {
        $installed = Join-Path $mods ($entry.FullName -replace '/', '\')
        $stream = $entry.Open()
        try { $sha = [Security.Cryptography.SHA256]::Create(); $want = [BitConverter]::ToString($sha.ComputeHash($stream)) } finally { $stream.Dispose() }
        $have = if (Test-Path -LiteralPath $installed) { (Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash -replace '(..)(?!$)', '$1-' } else { '' }
        if ($have -ne $want) { Write-Host "   differs: $($entry.FullName)" -ForegroundColor Red; $bad++ }
    }
}
finally { $archive.Dispose() }
if ($bad -gt 0) { exit 1 }
Write-Host "Deployed: $target is $($zips[0].Name)'s $folder" -ForegroundColor Green
