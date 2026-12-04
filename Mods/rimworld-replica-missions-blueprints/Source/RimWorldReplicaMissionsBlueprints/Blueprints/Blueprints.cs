using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // A building in a blueprint, plus the bills (work orders) it had when copied.
    public class SketchThingWithBills : SketchThing
    {
        public List<Bill> bills = new List<Bill>();

        public override SketchEntity DeepCopy()
        {
            var copy = (SketchThingWithBills)base.DeepCopy();
            copy.bills = bills.Select(CloneBill).ToList();
            return copy;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref bills, "bills", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (bills == null) bills = new List<Bill>();
                bills.RemoveAll(b => b == null || b.recipe == null);
            }
        }

        public static Bill CloneBill(Bill b)
        {
            Bill c = b.Clone();
            c.InitializeAfterClone(); // a unique id, so saved copies never clash
            return c;
        }
    }

    public class SavedBlueprint : IExposable
    {
        public string name = "Blueprint";
        public Sketch sketch = new Sketch();

        public int BuildingCount => sketch.Things.Count;
        public int FloorCount => sketch.Terrain.Count;
        public int BillCount => sketch.Things.OfType<SketchThingWithBills>().Sum(t => t.bills.Count);

        public string Summary
        {
            get
            {
                IntVec2 size = sketch.OccupiedSize;
                string s = size.x + "x" + size.z + ", " + BuildingCount + " buildings";
                if (FloorCount > 0) s += ", " + FloorCount + " floor tiles";
                if (BillCount > 0) s += ", " + BillCount + " bills";
                return s;
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name", "Blueprint");
            Scribe_Deep.Look(ref sketch, "sketch");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && sketch == null) sketch = new Sketch();
        }

        // Copy the player's buildings (and built floors) in these cells.
        public static SavedBlueprint Capture(Map map, IEnumerable<IntVec3> cells, bool buildings, bool floors, bool bills)
        {
            var bp = new SavedBlueprint();
            var seen = new HashSet<Thing>();
            foreach (IntVec3 c in cells)
            {
                if (!c.InBounds(map) || c.Fogged(map)) continue;
                if (floors)
                {
                    TerrainDef terrain = map.terrainGrid.TerrainAt(c);
                    if (terrain != null && terrain.BuildableByPlayer)
                    {
                        bp.sketch.AddTerrain(terrain, c, wipeIfCollides: false);
                    }
                }
                if (!buildings) continue;
                foreach (Thing thing in c.GetThingList(map))
                {
                    if (!(thing is Building) || !thing.def.BuildableByPlayer || thing.def.blueprintDef == null) continue;
                    if (thing.Faction != null && thing.Faction != Faction.OfPlayer) continue;
                    if (!seen.Add(thing)) continue;
                    var st = new SketchThingWithBills
                    {
                        def = thing.def,
                        stuff = thing.Stuff,
                        rot = thing.Rotation,
                        pos = thing.Position,
                        stackCount = 1,
                    };
                    if (bills && thing is IBillGiver giver && giver.BillStack != null)
                    {
                        foreach (Bill b in giver.BillStack.Bills)
                        {
                            st.bills.Add(SketchThingWithBills.CloneBill(b));
                        }
                    }
                    bp.sketch.Add(st, wipeIfCollides: false);
                }
            }
            if (bp.sketch.Entities.Count > 0) bp.sketch.MoveOccupiedCenterToZero();
            return bp;
        }
    }

    // Bills waiting for a building to finish at a spot where a blueprint was placed.
    public class PendingBills : IExposable
    {
        public Map map;
        public IntVec3 cell;
        public ThingDef def;
        public List<Bill> bills = new List<Bill>();

        public void ExposeData()
        {
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref cell, "cell");
            Scribe_Defs.Look(ref def, "def");
            Scribe_Collections.Look(ref bills, "bills", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && bills == null) bills = new List<Bill>();
        }
    }

    public class BlueprintComponent : GameComponent
    {
        public List<SavedBlueprint> blueprints = new List<SavedBlueprint>();
        public List<PendingBills> pending = new List<PendingBills>();

        public static BlueprintComponent Instance => Current.Game?.GetComponent<BlueprintComponent>();

        public BlueprintComponent(Game game) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref blueprints, "blueprints", LookMode.Deep);
            Scribe_Collections.Look(ref pending, "pendingBills", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (blueprints == null) blueprints = new List<SavedBlueprint>();
                if (pending == null) pending = new List<PendingBills>();
                pending.RemoveAll(p => p == null || p.map == null || p.def == null);
            }
        }

        public string NextName()
        {
            int n = blueprints.Count + 1;
            while (blueprints.Any(b => b.name == "Blueprint " + n)) n++;
            return "Blueprint " + n;
        }

        public void AddPending(Map map, IntVec3 cell, ThingDef def, List<Bill> bills)
        {
            pending.RemoveAll(p => p.map == map && p.cell == cell);
            pending.Add(new PendingBills { map = map, cell = cell, def = def, bills = bills.Select(SketchThingWithBills.CloneBill).ToList() });
        }

        // A building just finished: give it the bills its blueprint remembered.
        public void Notify_Built(Map map, IntVec3 cell, BuildableDef builtDef)
        {
            int i = pending.FindIndex(p => p.map == map && p.cell == cell && p.def == builtDef);
            if (i < 0) return;
            PendingBills entry = pending[i];
            pending.RemoveAt(i);

            IBillGiver giver = cell.GetThingList(map).FirstOrDefault(t => t.def == entry.def) as IBillGiver;
            if (giver?.BillStack == null) return;
            ThingDef def = entry.def;
            int added = 0;
            foreach (Bill saved in entry.bills)
            {
                if (saved.recipe == null || !def.AllRecipes.Contains(saved.recipe) || !saved.recipe.AvailableNow) continue;
                giver.BillStack.AddBill(SketchThingWithBills.CloneBill(saved));
                added++;
            }
            if (added > 0)
            {
                Messages.Message("Blueprint: added " + added + " bill" + (added == 1 ? "" : "s") + " to the new " + def.label + ".",
                    (Thing)giver, MessageTypeDefOf.SilentInput, false);
            }
        }

        public override void GameComponentTick()
        {
            // Now and then, forget bills whose blueprint was cancelled or destroyed.
            if (Find.TickManager.TicksGame % 2500 != 0 || pending.Count == 0) return;
            pending.RemoveAll(p => p.map == null || !Find.Maps.Contains(p.map) || !StillPlanned(p));
        }

        private static bool StillPlanned(PendingBills p)
        {
            if (!p.cell.InBounds(p.map)) return false;
            foreach (Thing t in p.cell.GetThingList(p.map))
            {
                if ((t is Blueprint_Build || t is Frame) && t.def.entityDefToBuild == p.def) return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
    public static class FrameCompletePatch
    {
        public static void Prefix(Frame __instance, out (Map map, IntVec3 cell, BuildableDef def) __state)
        {
            __state = (__instance.Map, __instance.Position, __instance.def.entityDefToBuild);
        }

        public static void Postfix((Map map, IntVec3 cell, BuildableDef def) __state)
        {
            if (__state.map == null) return;
            BlueprintComponent comp = BlueprintComponent.Instance;
            if (comp == null || comp.pending.Count == 0) return;
            try
            {
                comp.Notify_Built(__state.map, __state.cell, __state.def);
            }
            catch (System.Exception e)
            {
                Log.Warning("[RimWorld Replica Missions & Blueprints] Couldn't restore bills: " + e.Message);
            }
        }
    }
}
