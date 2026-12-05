# RimWorld Replica Portraits & Markers

![RimWorld Replica Portraits & Markers](About/Preview.png)

A RimWorld 1.7 mod that improves the colonist bar and lets you put markers on pawns. It replaces four mods with one:

- [DHM] Control Bar Plus
- [NL] Dynamic Portraits
- CM Color Coded Mood Bar
- Useful Marks

Turn those off when you use this one. The game warns you if any of them is still on.

<!--
Screenshots: save PNGs into the Screenshots folder next to this file with these names,
then delete this comment's start and end lines so the images show on GitHub.

![The colonist bar with mechs and animals in a row below the colonists](Screenshots/colonist-bar.png)
![Mod Settings with the live portrait preview](Screenshots/settings-preview.png)
![Markers on portraits and over pawns on the map](Screenshots/markers.png)
![The icon picker](Screenshots/icon-picker.png)
-->

## Features

### Colonist bar

- Shows your colony's mechs and tame animals on the colonist bar, next to the colonists or in their own row below them.
- Set the portrait size, and how many columns and rows of colonists the bar uses. It shrinks the portraits when everything doesn't fit.
- Change the colour and transparency of the portrait background, the frame, and the group frame.

### Portraits

- Framing for each kind of pawn (colonists, mechs, animals): zoom, position, facing direction, and whether to show headgear and clothes.
- Choose which parts of the tile to show: the name, the status icons and the mood glow.
- Lighting: portraits get darker when the pawn stands in the dark, as strongly as you like.
- Work-target icon showing what the pawn is working on, or the portrait split with the pawn they are working on.
- Weapon icon: follow the game's setting, or show it always, only when drafted, or never. Pick where it goes (9 places, inside or outside the tile), its size, and a square, round or no background.

### Needs and mood

- Need bars for mood, food, rest, energy, recreation and health, drawn inside the portrait or outside it on the left, right, top or bottom.
- Colour-coded mood: the mood bar changes colour by mood level, with colours you choose.

### Markers

- Markers are small coloured icons on a pawn's portrait, over the pawn on the map, or both.
- Put a marker on pawns by hand: select one or more pawns and use the **Markers** button.
- Or give a marker rules, and it shows on every pawn that matches. For example: hungry, tired, about to break, bleeding, a doctor, a good shooter, or inside a biosculpter pod or another building.
- 13 places on the portrait and 9 places around the pawn on the map.
- Pawns inside buildings, such as a biosculpter pod, still show their markers over the building.
- 274 icons from [game-icons.net](https://game-icons.net), plus the game's own item, weapon, apparel, animal and building icons. Every icon can be coloured, with an optional round background.
- A starter set is ready to use: Star, Doctor, Fighter, Crafter, Cook, Hungry, Tired, Break risk, Bleeding and Biosculpting.
- Markers set by hand are saved with your game.
- The order of your marker list is their priority. Use the arrows to reorder it. Higher markers show first everywhere.

### Form Caravan and Set to load

- In the Form Caravan screen and the Set to load window (shuttles and transport pods), each pawn's row shows their markers. Choose which markers show there with the caravan toggle on each marker.
- The pawns are sorted by marker when either window opens: pawns with your highest-priority marker first, pawns without markers last. You can turn this off, or pick another sort there.
- "Markers" is also added to the game's sort menus, including on the trade screen.

### Settings with a live preview

Open **Options > Mod Settings > RimWorld Replica Portraits & Markers**. The settings have tabs: Bar, Framing, Parts, Needs, Mood, Work and light, Weapon, and Markers. The preview shows your own colonists (or a sample pawn on the main menu) with every change as you make it, both on the colonist bar and on the map.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

## Building

See the [workspace README](../../README.md). In VS Code, run **Build all mods** (Ctrl+Shift+B). The DLL goes into `1.7/Assemblies`. Restart RimWorld afterwards.

## Credits

Marker icons in `Textures/Replica/Icons` are from [game-icons.net](https://game-icons.net) by Lorc, Delapouite and other contributors, licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). See [ICON-CREDITS.txt](ICON-CREDITS.txt) for each icon's author.
