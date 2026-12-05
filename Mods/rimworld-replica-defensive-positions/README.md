# RimWorld Replica Defensive Positions

![RimWorld Replica Defensive Positions](About/Preview.png)

A RimWorld 1.7 mod: save where your pawns should stand in a fight, as several named position sets, and send everyone back to them with one click. Keep a set for each kind of threat, such as "North wall", "Mech cluster" or "Drop pods inside".

## How it works

1. Draft your pawns.
2. Move them into position.
3. Press **Save positions** to save where they all stand, as a named set.
4. Later, click that set's button **under the colonist bar**: everyone in it is drafted again and walks back to their spot.

## Saving a set

1. Draft your colonists (and mechs) and move them where they should stand.
2. Select them and press **Save positions** (under the colonist bar, or the button on the pawns), then choose:
   - **New position set...** and give it a name.
   - **Update "set"**: adds the selected pawns to a set, or moves their spots to where they stand now. Everyone else in the set keeps their spot.
   - **Replace "set"**: the set becomes only the selected pawns, at these spots.

## Manning a set

Each of these drafts everyone in the set and sends them to their spots:

- **Under the colonist bar:** a row of buttons, one per set, always on screen while you're looking at the map. Click a set to man it; hover to see the spots; right-click to release it, update it with the selected pawns, or manage sets. While pawns are selected, a **Save positions** button joins the row. Mod Settings can move the row lower, put it in the top-left corner instead, or turn it off.
- **Man: set name** buttons appear when you select any colonist or mech, one per set. Hover over one to see the spots and a line from each pawn to theirs. Right-click it to release the set or manage your sets.
- The **castle button** in the bottom-right toolbar (by the zone and room toggles) mans or releases any set without selecting anyone first.
- **Hotkeys:** the first five sets can each have a key. Set them in Options > Keyboard under "man position set 1-5"; they're unassigned by default.

If a spot is blocked or can't be reached, the pawn goes to the nearest free spot. Pawns who are downed, gone, in a mental break or on another map are listed in a message.

**Release** (from the castle button, a Man button's right-click, or the manage window) undrafts everyone in the set.

## Managing sets

**Manage position sets...** (castle button or right-click) lists your sets:

- rename and reorder sets (the order sets which hotkey mans which set),
- man, release or delete a set,
- expand a set to see each pawn's spot and take pawns off it.

Hover over a set to see its spots on the map. Sets are saved with your game, for each map.

## Settings

Mod Settings let you place the set buttons under the colonist bar (with an adjustable gap) or in the top-left corner, or turn them off; turn off the buttons on pawns or the toolbar button, and choose how many Man buttons show on pawns (6 by default).

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

## Building

See the [workspace README](../../README.md). In VS Code, run **Build all mods** (Ctrl+Shift+B). The DLL goes into `1.7/Assemblies`. Restart RimWorld afterwards.

## Credits

Button icons in `Textures/ReplicaDP` are from [game-icons.net](https://game-icons.net) by Delapouite and Lorc, licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). See [ICON-CREDITS.txt](ICON-CREDITS.txt).
