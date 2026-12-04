# Creates a new mod in this workspace: About.xml, a C# project with Harmony ready, a Defs folder,
# adds it to the solution and the VS Code workspace, and links it into RimWorld's Mods folder.
#
#   powershell -ExecutionPolicy Bypass -File scripts\new-mod.ps1 -Name rimworld-replica-something -Title "RimWorld Replica Something"

param(
    [Parameter(Mandatory = $true)][string]$Name,   # folder name, e.g. rimworld-replica-trade-tweaks
    [Parameter(Mandatory = $true)][string]$Title   # shown in the game's mod list
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$modDir = Join-Path $root "Mods\$Name"
if (Test-Path $modDir) { throw "Mods\$Name already exists." }
if ($Name -notmatch '^[a-z0-9][a-z0-9-]*$') { throw "Use lowercase letters, numbers and dashes for -Name." }

# rimworld-replica-trade-tweaks -> RimWorldReplicaTradeTweaks
$ns = -join ($Name -split '-' | ForEach-Object { if ($_ -eq 'rimworld') { 'RimWorld' } else { $_.Substring(0, 1).ToUpper() + $_.Substring(1) } })
$packageId = 'replica.' + ($Name -replace '-', '')
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Write-File($path, $text) {
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [System.IO.File]::WriteAllText($path, $text, $utf8)
}

$titleXml = [System.Security.SecurityElement]::Escape($Title)
Write-File "$modDir\About\About.xml" @"
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>$titleXml</name>
  <author>Replica</author>
  <packageId>$packageId</packageId>
  <supportedVersions>
    <li>1.7</li>
  </supportedVersions>
  <modDependencies>
    <li>
      <packageId>brrainz.harmony</packageId>
      <displayName>Harmony</displayName>
      <steamWorkshopUrl>steam://url/CommunityFilePage/2009463077</steamWorkshopUrl>
    </li>
  </modDependencies>
  <loadAfter>
    <li>brrainz.harmony</li>
  </loadAfter>
  <description>$titleXml</description>
</ModMetaData>
"@
Write-File "$modDir\README.md" @"
# $Title

A RimWorld 1.7 mod.

## Features

-

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

## Building

See the [workspace README](../../README.md). In VS Code, run **Build all mods** (Ctrl+Shift+B). The DLL goes into ``1.7/Assemblies``. Restart RimWorld afterwards.
"@

New-Item -ItemType Directory -Force "$modDir\Defs" | Out-Null
Write-File "$modDir\Defs\.gitkeep" ''

Write-File "$modDir\Source\$ns\$ns.csproj" @"
<Project Sdk="Microsoft.NET.Sdk">
  <!-- Game references and shared settings come from Directory.Build.props at the workspace root. -->
  <PropertyGroup>
    <RootNamespace>$ns</RootNamespace>
    <AssemblyName>$ns</AssemblyName>
    <OutputPath>..\..\`$(GameVersion)\Assemblies\</OutputPath>
  </PropertyGroup>
</Project>
"@

Write-File "$modDir\Source\$ns\${ns}Mod.cs" @"
using HarmonyLib;
using Verse;

namespace $ns
{
    public class ${ns}Mod : Mod
    {
        public ${ns}Mod(ModContentPack content) : base(content)
        {
            new Harmony("$packageId").PatchAll(typeof(${ns}Mod).Assembly);
            Log.Message("[$Title] Loaded!");
        }
    }
}
"@

# Solution and workspace
dotnet sln (Join-Path $root 'rimworld-replica.sln') add "$modDir\Source\$ns\$ns.csproj" --solution-folder Mods | Out-Null

$wsPath = Join-Path $root 'rimworld-replica.code-workspace'
$wsText = [System.IO.File]::ReadAllText($wsPath)
# Insert a folder line just before the read-only RimWorld Data folder (kept last), keeping the file's own layout.
$dataLine = [regex]::Match($wsText, '(?m)^([ \t]*)\{ "name": "RimWorld Data[^\r\n]*')
if (-not $dataLine.Success) { throw "Couldn't find the RimWorld Data folder line in rimworld-replica.code-workspace." }
$indent = $dataLine.Groups[1].Value
$titleJson = $Title.Replace('\', '\\').Replace('"', '\"')
$newLine = $indent + '{ "name": "' + $titleJson + '", "path": "Mods/' + $Name + '" },' + "`n"
[System.IO.File]::WriteAllText($wsPath, $wsText.Insert($dataLine.Index, $newLine), $utf8)

& (Join-Path $PSScriptRoot 'link-mods.ps1')
Write-Host "Created Mods\$Name ($packageId). Build with Ctrl+Shift+B in VS Code, then enable it in RimWorld's Mods menu."
