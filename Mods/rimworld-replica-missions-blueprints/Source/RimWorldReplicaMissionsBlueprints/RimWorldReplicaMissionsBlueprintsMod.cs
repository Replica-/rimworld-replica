using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    public class MissionsBlueprintsSettings : ModSettings
    {
        // Away missions
        public bool crewUsesShuttleFood = true;
        public bool crewUsesShuttleStock = true;   // medicine and other "carry in inventory" items
        public bool crewUsesShuttleDrugs = true;
        public bool preferShuttleFoodAway = true;  // away from home, eat the shuttle's food before foraging

        // Blueprints
        public bool copyBuildings = true;
        public bool copyFloors = true;
        public bool copyBills = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref crewUsesShuttleFood, "crewUsesShuttleFood", true);
            Scribe_Values.Look(ref crewUsesShuttleStock, "crewUsesShuttleStock", true);
            Scribe_Values.Look(ref crewUsesShuttleDrugs, "crewUsesShuttleDrugs", true);
            Scribe_Values.Look(ref preferShuttleFoodAway, "preferShuttleFoodAway", true);
            Scribe_Values.Look(ref copyBuildings, "copyBuildings", true);
            Scribe_Values.Look(ref copyFloors, "copyFloors", true);
            Scribe_Values.Look(ref copyBills, "copyBills", true);
        }
    }

    public class RimWorldReplicaMissionsBlueprintsMod : Mod
    {
        public static MissionsBlueprintsSettings Settings;

        public RimWorldReplicaMissionsBlueprintsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<MissionsBlueprintsSettings>();
            new Harmony("replica.rimworldreplicamissionsblueprints").PatchAll(typeof(RimWorldReplicaMissionsBlueprintsMod).Assembly);
            Log.Message("[RimWorld Replica Missions & Blueprints] Loaded!");
        }

        public override string SettingsCategory() => "RimWorld Replica Missions & Blueprints";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var list = new Listing_Standard();
            list.Begin(inRect.LeftPart(0.6f));
            Text.Font = GameFont.Medium;
            list.Label("Away missions");
            Text.Font = GameFont.Small;
            list.Label("Pawns in a shuttle's crew can take what they need from that shuttle while it is on the same map.");
            list.CheckboxLabeled("Crew eat food from the shuttle", ref Settings.crewUsesShuttleFood,
                "When a crew member is hungry and has no food with them, they take a meal (or enough raw food) from the shuttle.");
            list.CheckboxLabeled("  Away from home, prefer the shuttle's food", ref Settings.preferShuttleFoodAway,
                "On maps that aren't your colony, crew eat the shuttle's food before foraging or eating whatever is lying around.");
            list.CheckboxLabeled("Crew restock their inventory from the shuttle", ref Settings.crewUsesShuttleStock,
                "Medicine and anything else set in a pawn's \"carry in inventory\" settings (Gear tab) is taken from the shuttle when they're short.");
            list.CheckboxLabeled("Crew take scheduled drugs from the shuttle", ref Settings.crewUsesShuttleDrugs,
                "Drugs due under the pawn's drug policy are taken from the shuttle.");
            list.Gap();
            Text.Font = GameFont.Medium;
            list.Label("Blueprints");
            Text.Font = GameFont.Small;
            list.Label("What Copy blueprint includes (also switchable on screen while copying):");
            list.CheckboxLabeled("Copy buildings", ref Settings.copyBuildings, "Include walls, doors, furniture, workbenches and so on.");
            list.CheckboxLabeled("Copy floors", ref Settings.copyFloors, "Include built floors when copying a blueprint.");
            list.CheckboxLabeled("Copy bills (work orders)", ref Settings.copyBills,
                "Remember the bills on workbenches you copy, and add them to the new workbench once it is built.");
            list.End();
        }
    }
}
