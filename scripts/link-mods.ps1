# Links every mod folder under Mods\ into RimWorld's Mods folder (as a junction), so the game
# loads them straight from this workspace. Safe to run again: existing correct links are kept.
#
#   powershell -ExecutionPolicy Bypass -File scripts\link-mods.ps1

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content (Join-Path $root 'Directory.Build.props') -Raw
$gameDir = ($props.Project.PropertyGroup | Where-Object { $_.RimWorldDir } | Select-Object -First 1).RimWorldDir
$gameMods = Join-Path $gameDir 'Mods'

if (-not (Test-Path $gameMods)) {
    throw "RimWorld Mods folder not found: $gameMods (check RimWorldDir in Directory.Build.props)"
}

foreach ($mod in Get-ChildItem (Join-Path $root 'Mods') -Directory) {
    $link = Join-Path $gameMods $mod.Name
    if (Test-Path $link) {
        $item = Get-Item $link -Force
        if ($item.LinkType -eq 'Junction' -and ($item.Target -contains $mod.FullName)) {
            Write-Host "ok      $($mod.Name)"
            continue
        }
        Write-Warning "skipped $($mod.Name): $link already exists and isn't a link to this workspace. Move or remove it first."
        continue
    }
    New-Item -ItemType Junction -Path $link -Target $mod.FullName | Out-Null
    Write-Host "linked  $($mod.Name) -> $link"
}
