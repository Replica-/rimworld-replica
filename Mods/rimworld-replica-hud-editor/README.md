# RimWorld Replica UI

![RimWorld Replica UI](About/Preview.png)

A RimWorld 1.7 mod that gathers the UI features I actually use from several UI mods into one, and adds a HUD edit mode for moving the screen around.

It replaces these mods (turn them off when you use this one):

| Mod | What came across |
|---|---|
| UI Not Included | Main tab buttons on a top bar, reordering and hiding them; turning bottom-right readouts on and off |
| RimHUD | A pawn readout beside the inspect pane |
| Health Display | A body picture beside the Health tab |
| Dubs Mint Menus | Architect search across every category |
| Show Buildable Material Count | Material counts in the build material menu |
| Quality Colors | Item names coloured by quality in trade and transfer lists |
| Chronos Pointer | Day/night bar and current-time line on the Schedule tab |
| Visible Wealth | A breakdown of colony wealth |

## HUD edit mode

Click the **drag button** in the bottom-right toolbar (or set a hotkey in Options > Keyboard, "HUD edit mode"). Every part of the HUD gets an outlined handle:

- **Drag** a handle to move that part. It snaps to 8 pixels; hold **Shift** for no snapping.
- **Scroll** over it to make it bigger or smaller.
- **Right-click** it to hide or show it, reset its position or size, or pick a size.
- **Done** (or Esc) leaves edit mode. **Reset all** puts everything back.

Movable parts: the colonist bar, resources, messages, alerts, letters, the mouse-over readout, this mod's pawn HUD and body health panels, and the bottom-right block. Each piece of that block can also be moved on its own: overlay toggles, time speed, date, weather, temperature and game conditions. Grab the whole block by the strip labelled "Time, date, weather (all)" just above it. A piece you move leaves the block, and the pieces above it close the gap. Hidden parts still show as a red outline in edit mode, so you can bring them back. Mod Settings also lists every part with a show checkbox and a reset button.

## Main tab buttons

In Mod Settings, turn on **Arrange the main tab buttons myself**, then for each button choose **Bottom**, **Top** or **Hidden**, and reorder them with the arrows. Buttons on top get their own bar along the top of the screen; the colonist bar, resources and messages move down to make room (you can turn that off). Hidden buttons still open with their hotkeys. The Menu button can't be hidden.

## Bottom-right readouts

Turn off any of: the overlay and zone toggles, the time speed buttons, the date, the weather, the temperature, and game conditions. If you turn off the overlay toggles, this mod's buttons go too; use the hotkey or Mod Settings to reach edit mode.

## Look: colours, shading and gradients

Turn on **Use my own look for windows, the tab bar and HUD panels**, then pick a preset (Vanilla, Midnight glass, Slate bevel, Mint fade, Warm brass, Sunset, Clear glass) and adjust from there. Each surface has its own style:

- **Windows**
- **Panel sections** inside windows
- **Main tab buttons** (the bottom bar, and the top bar if you use one), plus their colour under the mouse, the open tab's colour and the text colour
- **HUD panels**: the pawn HUD, body health picture and sky dial

For each, choose the shading (**Flat**, **Gradient down**, **Gradient up**, **Gradient across**, **Bevel**, **Glass** or **Inner shadow**), the first and second colours, the border colour and the border width (0-4). A preview shows the result as you go. The mouse-over highlight colour can be changed too.

## Sky dial

A round window on the sky, bottom right by default:

- The **sun and moon** travel across it through the day: up on the left at 6h, overhead at noon, down on the right at 18h. They set behind the ground at night.
- The **sky colour** follows the daylight (night blue, dawn orange, day blue) and greys over under cloud. **Stars** come out at night, and an **aurora** shows when there is one.
- A **weather picture**: clouds, rain, thunderstorm, dry lightning, snow, fog or dust. Heat shimmer shows in a heat wave or above 38°C, and a snowflake in a cold snap or below -15°C. Eclipse, toxic fallout and volcanic winter tint the sky.
- Underneath: the **outdoor temperature** (coloured from cold blue to hot red), the weather and hour, and the date.
- **Hover** for the time to the minute, daylight, the weather description, the temperature under the mouse, wind, and every active condition with time left.

By default it replaces the separate weather, temperature and date readouts (Mod Settings can keep them). Move or resize it in HUD edit mode.

## Pawn info

- **Pawn HUD:** select one pawn and a panel appears beside the inspect pane with health, mood (with mental break thresholds), food, rest, recreation, energy or suppression, warnings (bleeding with time to death, needs tending, downed, mental state, mental break risk), what they're doing, their schedule, outfit, food policy and allowed area, and their skills with passions.
- **Body health picture:** open a pawn's Health tab and a picture of the body sits beside it. Head, torso, arms and legs are coloured from green to red by their most damaged part, black where a part is missing, and flash red where they bleed. Hover a part for its injuries. Whole-body conditions are listed underneath. The **-** button minimises it.

## Menus

- **Architect search:** while you type in the architect menu's search box, the grid shows the matches from every category at once. Optionally, the search box takes the keyboard as soon as the menu opens.
- **Material counts:** when you pick the material for a building, each option shows how much you have and how much the building needs.
- **Quality colours:** item names in trade, caravan and transport lists are coloured by quality (colours adjustable).

## Schedule and wealth

- **Schedule tab:** a bar above the hour numbers shows daylight through the day, with an arrow at the current time, and a line runs through every pawn's schedule at the current time.
- **Wealth:** the **silver button** in the bottom-right toolbar opens a breakdown of your colony's wealth: items, buildings, floors and pawns, each listed by kind from most to least valuable. **Raid point mode** counts buildings and floors at half, the way raid size is worked out.

## Works with

- **RimWorld Replica Defensive Positions:** its buttons under the colonist bar follow the bar when you move or resize it.
- **Dynamic Trade Interface** draws its own trade list, so quality colours may not show there.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

## Building

See the [workspace README](../../README.md). In VS Code, run **Build all mods** (Ctrl+Shift+B). The DLL goes into `1.7/Assemblies`. Restart RimWorld afterwards.
