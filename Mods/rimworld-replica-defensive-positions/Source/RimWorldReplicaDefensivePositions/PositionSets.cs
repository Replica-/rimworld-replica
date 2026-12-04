using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldReplicaDefensivePositions
{
    public class PositionEntry : IExposable
    {
        public Pawn pawn;
        public IntVec3 cell;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref cell, "cell");
        }
    }

    // A named set of positions: "this pawn goes here".
    public class PositionSet : IExposable
    {
        public string name = "Positions";
        public List<PositionEntry> entries = new List<PositionEntry>();

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) entries.RemoveAll(e => e.pawn == null || e.pawn.Discarded);
            Scribe_Values.Look(ref name, "name", "Positions");
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (entries == null) entries = new List<PositionEntry>();
                entries.RemoveAll(e => e == null || e.pawn == null);
            }
        }

        public PositionEntry EntryFor(Pawn p) => entries.Find(e => e.pawn == p);

        // Add or move these pawns' spots to where they stand now.
        public void Set(IEnumerable<Pawn> pawns)
        {
            foreach (Pawn p in pawns)
            {
                PositionEntry e = EntryFor(p);
                if (e == null) entries.Add(new PositionEntry { pawn = p, cell = p.Position });
                else e.cell = p.Position;
            }
        }

        public string Summary => entries.Count + (entries.Count == 1 ? " pawn" : " pawns");
    }

    // Position sets belong to a map.
    public class DefensivePositionsComponent : MapComponent
    {
        public List<PositionSet> sets = new List<PositionSet>();

        public DefensivePositionsComponent(Map map) : base(map) { }

        public static DefensivePositionsComponent For(Map map) => map?.GetComponent<DefensivePositionsComponent>();

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref sets, "positionSets", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && sets == null) sets = new List<PositionSet>();
        }

        public string NextName()
        {
            int n = sets.Count + 1;
            while (sets.Any(s => s.name == "Positions " + n)) n++;
            return "Positions " + n;
        }

        public static bool CanTakePosition(Pawn p) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && p.drafter != null && !p.InMentalState
            && (p.IsColonistPlayerControlled || p.IsColonyMechPlayerControlled);

        // Draft everyone in the set and send them to their spots.
        public void Man(PositionSet set)
        {
            var moved = new List<string>();
            var unavailable = new List<string>();
            var taken = new HashSet<IntVec3>();
            foreach (PositionEntry e in set.entries)
            {
                Pawn p = e.pawn;
                if (p == null || p.Dead) continue;
                if (p.MapHeld != map || !CanTakePosition(p))
                {
                    unavailable.Add(p.LabelShortCap);
                    continue;
                }
                if (!p.Drafted) p.drafter.Drafted = true;
                if (!p.Drafted)
                {
                    unavailable.Add(p.LabelShortCap);
                    continue;
                }
                IntVec3 dest = e.cell;
                if (!dest.InBounds(map) || !dest.Standable(map) || taken.Contains(dest) || !p.CanReach(dest, PathEndMode.OnCell, Danger.Deadly))
                {
                    dest = RCellFinder.BestOrderedGotoDestNear(e.cell, p, c => !taken.Contains(c));
                }
                if (!dest.IsValid)
                {
                    unavailable.Add(p.LabelShortCap);
                    continue;
                }
                taken.Add(dest);
                if (p.Position != dest)
                {
                    Job job = JobMaker.MakeJob(JobDefOf.Goto, dest);
                    job.playerForced = true;
                    p.jobs.TryTakeOrderedJob(job, JobTag.DraftedOrder);
                }
                moved.Add(p.LabelShortCap);
            }
            string msg = "Manning \"" + set.name + "\": " + moved.Count + (moved.Count == 1 ? " pawn" : " pawns") + " taking position.";
            if (unavailable.Count > 0) msg += " Can't take position: " + string.Join(", ", unavailable) + ".";
            Messages.Message(msg, unavailable.Count > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, false);
        }

        // Undraft everyone in the set.
        public void Release(PositionSet set)
        {
            int n = 0;
            foreach (PositionEntry e in set.entries)
            {
                Pawn p = e.pawn;
                if (p != null && p.Spawned && p.MapHeld == map && p.drafter != null && p.Drafted)
                {
                    p.drafter.Drafted = false;
                    n++;
                }
            }
            Messages.Message("Released \"" + set.name + "\": " + n + (n == 1 ? " pawn" : " pawns") + " undrafted.", MessageTypeDefOf.SilentInput, false);
        }

        // Ask for a set's spots to be drawn this frame. Safe to call from GUI code (buttons, menus, windows):
        // the drawing itself happens in MapComponentUpdate, where map overlays can be drawn.
        private PositionSet previewSet;
        private int previewFrame = -1;

        public void ShowPreview(PositionSet set)
        {
            previewSet = set;
            previewFrame = Time.frameCount;
        }

        public override void MapComponentUpdate()
        {
            if (previewSet != null && Time.frameCount - previewFrame <= 1 && Find.CurrentMap == map && sets.Contains(previewSet))
            {
                DrawPreview(previewSet);
            }
        }

        // Spots and lines to each pawn (call only from Update-time code; GUI code uses ShowPreview).
        public void DrawPreview(PositionSet set)
        {
            var cells = new List<IntVec3>();
            foreach (PositionEntry e in set.entries)
            {
                if (!e.cell.InBounds(map)) continue;
                cells.Add(e.cell);
                if (e.pawn != null && e.pawn.Spawned && e.pawn.Map == map)
                {
                    GenDraw.DrawLineBetween(e.pawn.TrueCenter(), e.cell.ToVector3Shifted(), SimpleColor.Yellow);
                }
            }
            if (cells.Count > 0) GenDraw.DrawFieldEdges(cells, new Color(1f, 0.85f, 0.2f));
        }

        // Optional hotkeys: Options > Keyboard > "Man position set 1..5".
        public override void MapComponentOnGUI()
        {
            if (Find.CurrentMap != map) return;
            if (RimWorldReplicaDefensivePositionsMod.Settings.showScreenPanel && !Find.UIRoot.screenshotMode.FiltersCurrentEvent)
            {
                QuickPanel.Draw(this);
            }
            if (Event.current.type != EventType.KeyDown) return;
            for (int i = 0; i < DPKeys.ManSet.Length && i < sets.Count; i++)
            {
                KeyBindingDef key = DPKeys.ManSet[i];
                if (key != null && key.KeyDownEvent)
                {
                    Man(sets[i]);
                    Event.current.Use();
                    return;
                }
            }
        }
    }

    [DefOf]
    public static class DPKeyDefs
    {
        public static KeyBindingDef Replica_ManPositionSet1;
        public static KeyBindingDef Replica_ManPositionSet2;
        public static KeyBindingDef Replica_ManPositionSet3;
        public static KeyBindingDef Replica_ManPositionSet4;
        public static KeyBindingDef Replica_ManPositionSet5;

        static DPKeyDefs()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DPKeyDefs));
        }
    }

    public static class DPKeys
    {
        private static KeyBindingDef[] manSet;
        public static KeyBindingDef[] ManSet => manSet ?? (manSet = new[]
        {
            DPKeyDefs.Replica_ManPositionSet1, DPKeyDefs.Replica_ManPositionSet2, DPKeyDefs.Replica_ManPositionSet3,
            DPKeyDefs.Replica_ManPositionSet4, DPKeyDefs.Replica_ManPositionSet5,
        });
    }

    [StaticConstructorOnStartup]
    public static class DPTextures
    {
        public static readonly Texture2D Sets = ContentFinder<Texture2D>.Get("ReplicaDP/castle");
        public static readonly Texture2D Man = ContentFinder<Texture2D>.Get("ReplicaDP/checked-shield");
        public static readonly Texture2D Save = ContentFinder<Texture2D>.Get("ReplicaDP/flag-objective");
    }
}
