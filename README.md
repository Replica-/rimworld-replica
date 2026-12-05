# RimWorld Replica

![RimWorld Replica](branding/banner.png)

My RimWorld 1.7 mods, one workspace. Each mod lives in its own folder under `Mods/`.

| Mod | Folder | What it does |
|---|---|---|
| [RimWorld Replica Portraits & Markers](Mods/rimworld-replica-portraits-markers/README.md) | `Mods/rimworld-replica-portraits-markers` | Mechs and animals on the colonist bar, adjustable bar layout and portraits, need bars, colour-coded mood, work-target and weapon icons, lighting, and markers (by hand or by rules) on portraits and over pawns. Settings with a live preview. |
| [RimWorld Replica Missions & Blueprints](Mods/rimworld-replica-missions-blueprints/README.md) | `Mods/rimworld-replica-missions-blueprints` | Shuttle away missions: the Set to load window remembers the crew and supplies, and crew take food, medicine and drugs from their shuttle. Blueprints: copy part of your base (buildings, floors and workbench bills) and build it again anywhere. |
| [RimWorld Replica Defensive Positions](Mods/rimworld-replica-defensive-positions/README.md) | `Mods/rimworld-replica-defensive-positions` | Named sets of defensive positions: one click or a hotkey drafts the pawns in a set and sends them to their saved spots. |
| [RimWorld Replica UI](Mods/rimworld-replica-hud-editor/README.md) | `Mods/rimworld-replica-hud-editor` | HUD edit mode (drag, resize or hide parts of the screen), main tab bar arranging, readout toggles, colour theme, pawn HUD, body health picture, architect search across categories, material counts, quality colours, schedule time bar and a wealth breakdown. Replaces eight UI mods. |

## Setup

- RimWorld 1.7 at `D:\SteamLibrary\steamapps\common\RimWorld` and the Harmony mod from the Steam Workshop. If either moves, change the paths in `Directory.Build.props`.
- .NET SDK 10. RimWorld 1.7 runs on .NET 10, and the mods compile against the game's API from the [Krafs.Rimworld.Ref](https://www.nuget.org/packages/Krafs.Rimworld.Ref) package. When the game updates, change `RimWorldRefVersion` (and `GameVersion` for a new major version) in `Directory.Build.props`.
- Open `rimworld-replica.code-workspace` in VS Code.

## Everyday use (VS Code: Terminal > Run Task)

- **Build all mods** (Ctrl+Shift+B): builds every mod into its `1.7/Assemblies` folder.
- **Build and launch RimWorld**.
- **Link mods into RimWorld**: links each `Mods/*` folder into the game's `Mods` folder, so the game loads them straight from here. Run it after cloning on a new PC.
- **New mod**: asks for a folder name and title, then creates the mod (About.xml, README, C# project with Harmony, Defs), adds it to the solution and workspace, and links it into the game.

## Branding

Each mod has `About/ModIcon.png` (its icon in the game's mod list) and `About/Preview.png` (the mod list and Steam Workshop picture), plus `branding/banner.png` for this README. They're all drawn by `scripts/make-branding.py`: a shared dark badge, with each mod's own colour and emblem. To change a name, tagline, colour or emblem, edit the `MODS` list in the script and run `python scripts/make-branding.py` (needs Pillow). For a new mod, add an entry with an emblem function.

Restart RimWorld after building: the game only loads mod code at startup.

## Credits

Icons in these folders are from [game-icons.net](https://game-icons.net) (Lorc, Delapouite and other contributors), licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Each mod's `ICON-CREDITS.txt` lists the author of every icon.

- `Mods/rimworld-replica-portraits-markers/Textures/Replica/Icons` (marker icons)
- `Mods/rimworld-replica-missions-blueprints/Textures/ReplicaMB` (blueprint buttons)
- `Mods/rimworld-replica-defensive-positions/Textures/ReplicaDP` (position set buttons)
