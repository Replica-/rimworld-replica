# RimWorld Replica Missions & Blueprints

A RimWorld 1.7 mod with two parts: away-mission settings for shuttles, and blueprints you copy from your base and build again elsewhere.

## Away missions

Needs the Odyssey DLC (its player shuttle). Select a shuttle to see two new buttons:

- **Mission...** sets the shuttle's crew and supplies.
  - **Crew:** tick the colonists, mechs and animals who go on this mission.
  - **Supplies:** add items with **+ Add supply** (searchable; items you have in storage are listed first) and set how many of each to keep in the shuttle. Each line shows how many are aboard and how many are in storage.
- **Load mission** loads whatever is missing: it queues the supplies not yet aboard and sends the crew to board, using the game's own loading. It tells you if there isn't enough of something, or if a crew member can't board right now.
- The shuttle's own load window also opens with the mission's crew and missing supplies already ticked.
- The shuttle's info panel shows how much of the mission is ready: crew aboard and supplies stocked.

### Crew use the shuttle's supplies

While they're on the same map as their shuttle, crew take what they need from it:

- **Food:** a hungry crew member with no food on them takes a meal (or enough raw food) from the shuttle and eats it. Away from home, they eat the shuttle's food before foraging.
- **Medicine and other carried items:** anything set in a pawn's "carry in inventory" settings (Gear tab), such as medicine, is topped up from the shuttle.
- **Drugs:** drugs due under the pawn's drug policy are taken from the shuttle.

Turn this off for one shuttle in its Mission window, or for each kind of supply in Mod Settings.

## Blueprints

Two new tools in **Architect > Orders**:

- **Copy blueprint:** drag over part of your base. It saves the buildings (walls, doors, furniture, workbenches, conduits and so on), the built floors, and the bills (work orders) on every workbench. Give it a name.
  - While the tool is selected, tick boxes at the bottom left choose what's copied: **Buildings**, **Floors** and **Workbench bills**. Untick Buildings to copy only floors, or untick Floors to leave them out. The choice is remembered.
- **Place blueprint:** pick a saved blueprint, rotate it with Q and E, and click to place it. A ghost shows where everything goes, red where something is blocked. Colonists build it like any other blueprint.
- **Bills come back:** when a copied workbench is finished, it gets the bills it had when you copied it: same recipes, counts, ingredient settings and restrictions.
- **Manage blueprints...** (in the Place blueprint menu) renames, reorders, places or deletes your blueprints.

Blueprints are saved with your game. The same Buildings / Floors / bills choices are also in Mod Settings.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- Odyssey DLC for away missions (blueprints work without it)

## Building

See the [workspace README](../../README.md). In VS Code, run **Build all mods** (Ctrl+Shift+B). The DLL goes into `1.7/Assemblies`. Restart RimWorld afterwards.

## Credits

Button icons in `Textures/ReplicaMB` are from [game-icons.net](https://game-icons.net) by Lorc and Delapouite, licensed under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). See [ICON-CREDITS.txt](ICON-CREDITS.txt).
