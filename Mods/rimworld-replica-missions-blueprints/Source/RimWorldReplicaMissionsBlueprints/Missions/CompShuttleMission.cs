using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // One supply line of a mission: "keep this many of this item in the shuttle".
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

    // Mission settings for a player shuttle: its crew and the supplies it should carry.
    // Added to every Building_PassengerShuttle def at startup, so it travels with the shuttle.
    public class CompShuttleMission : ThingComp
    {
        public List<Pawn> crew = new List<Pawn>();
        public List<SupplyEntry> supplies = new List<SupplyEntry>();
        public bool crewMayUseSupplies = true;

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
            Scribe_Values.Look(ref crewMayUseSupplies, "crewMayUseSupplies", true);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (crew == null) crew = new List<Pawn>();
                crew.RemoveAll(p => p == null);
                if (supplies == null) supplies = new List<SupplyEntry>();
                supplies.RemoveAll(s => s == null || s.def == null);
            }
        }

        // ---- Counting ----

        public int CountAboard(ThingDef def)
        {
            int n = 0;
            foreach (Thing t in Transporter.innerContainer)
            {
                if (t.def == def) n += t.stackCount;
            }
            return n;
        }

        public int CountQueued(ThingDef def)
        {
            if (Transporter.leftToLoad == null) return 0;
            int n = 0;
            foreach (TransferableOneWay tr in Transporter.leftToLoad)
            {
                if (tr.HasAnyThing && tr.ThingDef == def) n += tr.CountToTransfer;
            }
            return n;
        }

        public bool IsAboard(Pawn p) => Transporter.innerContainer.Contains(p);

        public SupplyEntry SupplyFor(ThingDef def) => supplies.Find(s => s.def == def);

        // ---- Loading ----

        // Queue everything the mission still needs: missing supplies and crew not yet aboard.
        public void LoadMission()
        {
            Map map = parent.Map;
            CompTransporter t = Transporter;
            if (map == null || t == null) return;
            var group = new List<CompTransporter> { t };
            if (!t.LoadingInProgressOrReadyToLaunch)
            {
                TransporterUtility.InitiateLoading(group);
            }

            // Supplies
            List<Thing> items = TransporterUtility.AllSendableItems(group, map).ToList();
            var shortfall = new List<string>();
            int queuedItems = 0;
            foreach (SupplyEntry s in supplies)
            {
                int need = s.count - CountAboard(s.def) - CountQueued(s.def);
                foreach (Thing thing in items)
                {
                    if (need <= 0) break;
                    if (thing.def != s.def || t.LeftToLoadContains(thing)) continue;
                    int take = Mathf.Min(need, thing.stackCount);
                    var tr = new TransferableOneWay();
                    tr.things.Add(thing);
                    t.AddToTheToLoadList(tr, take);
                    need -= take;
                    queuedItems += take;
                }
                if (need > 0) shortfall.Add(need + "x " + s.def.label);
            }

            // Crew
            var sendable = new HashSet<Pawn>(TransporterUtility.AllSendablePawns(group, map));
            var missing = new List<string>();
            foreach (Pawn p in crew)
            {
                if (IsAboard(p) || t.LeftToLoadContains(p)) continue;
                if (!sendable.Contains(p))
                {
                    missing.Add(p.LabelShortCap);
                    continue;
                }
                var tr = new TransferableOneWay();
                tr.things.Add(p);
                t.AddToTheToLoadList(tr, 1);
            }

            // Everyone queued to board walks over together (and helps load on the way).
            var boarding = new List<Pawn>();
            if (t.leftToLoad != null)
            {
                foreach (TransferableOneWay tr in t.leftToLoad)
                {
                    if (tr.CountToTransfer > 0 && tr.AnyThing is Pawn p && p.Spawned) boarding.Add(p);
                }
            }
            if (boarding.Count > 0)
            {
                TransporterUtility.MakeLordsAsAppropriate(boarding, group, map);
            }

            var msg = new StringBuilder();
            msg.Append(parent.LabelCap + ": loading the mission.");
            if (shortfall.Count > 0) msg.Append(" Not enough on the map: " + string.Join(", ", shortfall) + ".");
            if (missing.Count > 0) msg.Append(" Can't board now: " + string.Join(", ", missing) + ".");
            Messages.Message(msg.ToString(), parent, shortfall.Count + missing.Count > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, false);
        }

        // ---- UI ----

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer || Transporter == null) yield break;

            yield return new Command_Action
            {
                defaultLabel = "Mission...",
                defaultDesc = "Choose this shuttle's crew and the supplies it should carry. Crew can take food, medicine and drugs from the shuttle when they need them.",
                icon = MissionTextures.Mission,
                action = () => Find.WindowStack.Add(new Dialog_ShuttleMission(this)),
            };

            var load = new Command_Action
            {
                defaultLabel = "Load mission",
                defaultDesc = "Load the mission's missing supplies and send its crew aboard.",
                icon = MissionTextures.Load,
                action = LoadMission,
            };
            if (!HasMission) load.Disable("Set a crew or supplies with Mission... first.");
            else if (!parent.Spawned) load.Disable("The shuttle must be on a map.");
            yield return load;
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
    public static class MissionTextures
    {
        public static readonly Texture2D Mission = ContentFinder<Texture2D>.Get("ReplicaMB/rocket");
        public static readonly Texture2D Load = ContentFinder<Texture2D>.Get("ReplicaMB/cardboard-box");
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
