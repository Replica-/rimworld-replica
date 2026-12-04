using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // One supply line of a mission: "this many of this item go in the shuttle".
    public class SupplyEntry : IExposable
    {
        public ThingDef def;
        public int count = 1;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref count, "count", 1);
        }
    }

    // A player shuttle's mission: the crew and supplies last chosen in its "Set to load" window,
    // which opens with them ticked next time. Added to every Building_PassengerShuttle def at startup,
    // so it travels with the shuttle.
    public class CompShuttleMission : ThingComp
    {
        public List<Pawn> crew = new List<Pawn>();
        public List<SupplyEntry> supplies = new List<SupplyEntry>();
        public bool rememberMission = true;
        public bool crewMayUseSupplies = true;
        public bool autoSelectSupplies = false;
        public float supplyDays = 7f;

        private CompTransporter transporter;
        public CompTransporter Transporter => transporter ?? (transporter = parent.TryGetComp<CompTransporter>());

        public bool HasMission => crew.Count > 0 || supplies.Count > 0;

        public override void PostExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                crew.RemoveAll(p => p == null || p.Discarded);
            }
            Scribe_Collections.Look(ref crew, "missionCrew", LookMode.Reference);
            Scribe_Collections.Look(ref supplies, "missionSupplies", LookMode.Deep);
            Scribe_Values.Look(ref rememberMission, "rememberMission", true);
            Scribe_Values.Look(ref crewMayUseSupplies, "crewMayUseSupplies", true);
            Scribe_Values.Look(ref autoSelectSupplies, "autoSelectSupplies", false);
            Scribe_Values.Look(ref supplyDays, "supplyDays", 7f);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (crew == null) crew = new List<Pawn>();
                crew.RemoveAll(p => p == null);
                if (supplies == null) supplies = new List<SupplyEntry>();
                supplies.RemoveAll(s => s == null || s.def == null);
            }
        }

        public int CountAboard(ThingDef def)
        {
            int n = 0;
            foreach (Thing t in Transporter.innerContainer)
            {
                if (t.def == def) n += t.stackCount;
            }
            return n;
        }

        public bool IsAboard(Pawn p) => Transporter.innerContainer.Contains(p);

        // Save what was just accepted in the load window as the mission (or forget it).
        public void SetMission(IEnumerable<Pawn> pawns, IEnumerable<SupplyEntry> items)
        {
            crew.Clear();
            supplies.Clear();
            if (!rememberMission) return;
            crew.AddRange(pawns.Distinct());
            supplies.AddRange(items);
        }

        public override string CompInspectStringExtra()
        {
            if (!HasMission) return null;
            int crewAboard = crew.Count(IsAboard);
            int suppliesReady = supplies.Count(s => CountAboard(s.def) >= s.count);
            return "Mission: crew " + crewAboard + "/" + crew.Count + " aboard, supplies " + suppliesReady + "/" + supplies.Count + " stocked";
        }
    }

    // Icons from game-icons.net (see ICON-CREDITS.txt).
    [StaticConstructorOnStartup]
    public static class MBTextures
    {
        public static readonly Texture2D CopyBlueprint = ContentFinder<Texture2D>.Get("ReplicaMB/treasure-map");
        public static readonly Texture2D PlaceBlueprint = ContentFinder<Texture2D>.Get("ReplicaMB/hammer-nails");
    }

    // Give every player shuttle the mission comp.
    [StaticConstructorOnStartup]
    public static class AddMissionCompToShuttles
    {
        static AddMissionCompToShuttles()
        {
            int n = 0;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.thingClass == null || !typeof(Building_PassengerShuttle).IsAssignableFrom(def.thingClass)) continue;
                if (def.comps == null) def.comps = new List<CompProperties>();
                if (def.comps.Any(c => c.compClass == typeof(CompShuttleMission))) continue;
                def.comps.Add(new CompProperties { compClass = typeof(CompShuttleMission) });
                n++;
            }
            if (n == 0) Log.Message("[RimWorld Replica Missions & Blueprints] No player shuttles found (they come with the Odyssey DLC); away missions are off.");
        }
    }
}
