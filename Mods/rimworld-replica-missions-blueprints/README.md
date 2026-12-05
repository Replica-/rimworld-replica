# RimWorld Replica Missions & Blueprints

![RimWorld Replica Missions & Blueprints](About/Preview.png)

A RimWorld 1.7 mod with two parts: away-mission settings for shuttles, and blueprints you copy from your base and build again elsewhere.

## Away missions

Needs the Odyssey DLC (its player shuttle). The shuttle's own **Set to load** window remembers your choices:

- Pick the crew and items as usual and press **Accept**. Those choices become the shuttle's mission.
- Next time you open **Set to load**, the mission's crew and whatever supplies are missing from the shuttle are already ticked. Change anything you like and press Accept again; the mission is updated to match.
- **Reset** clears the window as usual, for a one-off load.
- Two options sit between Cancel and Reset:
  - **Remember as mission** (on by default): untick it before pressing Accept to forget the mission.
  - **Crew use shuttle supplies:** see below.
- At the top of the **Items** tab: **Automatically select travel supplies**, like Form Caravan has. A shuttle has no route when it's loaded, so a **Target days** box beside it sets how many days to pack for (1 to 60, 7 by default). It picks:
  - **Food:** enough for each selected pawn for that many days, from what each will eat (animals get their own feed). It prefers food that won't spoil during the trip, then the nicest meals.
  - **Medicine:** 2 per person, the best their medical care setting allows.
  - **Hemogen packs:** one per two days for hemogenic pawns (Biotech).

  It stays within the shuttle's mass limit, and re-picks when you change who's going or the days. You can still adjust the food and medicine by hand afterwards. It works any time before launch: if loading has started, what's already aboard counts toward the target and only the rest is added. It's remembered per shuttle.
- The shuttle's info panel shows how much of the mission is ready: crew aboard and supplies stocked.

### Crew use the shuttle's supplies

While they're on the same map as their shuttle, crew take what they need from it:

- **Food:** a hungry crew member with no food on them takes a meal (or enough raw food) from the shuttle and eats it. Away from home, they eat the shuttle's food before foraging.
- **Medicine and other carried items:** anything set in a pawn's "carry in inventory" settings (Gear tab), such as medicine, is topped up from the shuttle.
- **Drugs:** drugs due under the pawn's drug policy are taken from the shuttle.

Turn this off for one shuttle with **Crew use shuttle supplies** in its Set to load window, or for each kind of supply in Mod Settings.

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
