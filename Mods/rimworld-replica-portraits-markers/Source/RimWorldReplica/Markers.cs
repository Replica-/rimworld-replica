using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Positions on the colonist-bar portrait. (Order matters: saved settings store the number.)
    public enum MarkerPlace
    {
        TopLeft, TopRight, BottomLeft, BottomRight, AboveTile,
        TopCentre, BottomCentre, Centre, LeftMiddle, RightMiddle,
        BelowTile, OutsideLeft, OutsideRight
    }

    // Positions around the pawn on the map.
    public enum PawnMarkerPlace { Above, Below, Left, Right, OnPawn, AboveLeft, AboveRight, BelowLeft, BelowRight }
    public enum KindFilter { All, Colonists, Animals, Mechs }

    public enum RuleCondition
    {
        Drafted, Downed, Bleeding, HealthBelow, MoodBelow, BreakRisk, FoodBelow, RestBelow,
        Sick, Idle, Sleeping, MentalState, Inspired, SkillAtLeast, SkillPassion, HasTrait, Slave,
        InBiosculpter, InsideBuilding
    }

    // A marker the player designs: an icon (from the game's own art), colours, and where it shows.
    public class Marker : IExposable
    {
        public int id;
        public string name = "New marker";
        public string icon = "tex:UI/Icons/ColonistBar/Inspired";
        public Color tint = Color.white;
        public bool background = true;
        public Color backgroundColour = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        public bool onPortrait = true;
        public bool onPawn = true;
        public bool onCaravan = true;

        public Texture2D Texture => Icons.FromKey(icon);

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref name, "name", "Marker");
            Scribe_Values.Look(ref icon, "icon");
            Scribe_Values.Look(ref tint, "tint", Color.white);
            Scribe_Values.Look(ref background, "background", true);
            Scribe_Values.Look(ref backgroundColour, "backgroundColour", new Color(0.15f, 0.15f, 0.15f, 0.85f));
            Scribe_Values.Look(ref onPortrait, "onPortrait", true);
            Scribe_Values.Look(ref onPawn, "onPawn", true);
            Scribe_Values.Look(ref onCaravan, "onCaravan", true);
        }
    }

    // "If <condition> then show <marker>", optionally only for one kind of pawn.
    public class MarkerRule : IExposable
    {
        public bool enabled = true;
        public RuleCondition condition = RuleCondition.Drafted;
        public float value = 0.3f;     // threshold (0..1), break level (1..3) or skill level (0..20)
        public string defName;         // skill or trait
        public KindFilter kinds = KindFilter.All;
        public int markerId = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref condition, "condition", RuleCondition.Drafted);
            Scribe_Values.Look(ref value, "value", 0.3f);
            Scribe_Values.Look(ref defName, "defName");
            Scribe_Values.Look(ref kinds, "kinds", KindFilter.All);
            Scribe_Values.Look(ref markerId, "markerId", -1);
        }

        public bool NeedsValue => condition == RuleCondition.HealthBelow || condition == RuleCondition.MoodBelow
            || condition == RuleCondition.FoodBelow || condition == RuleCondition.RestBelow;

        public bool NeedsSkill => condition == RuleCondition.SkillAtLeast || condition == RuleCondition.SkillPassion;

        public bool Matches(Pawn pawn)
        {
            if (!enabled) return false;
            switch (kinds)
            {
                case KindFilter.Colonists: if (!pawn.RaceProps.Humanlike) return false; break;
                case KindFilter.Animals: if (!pawn.RaceProps.Animal) return false; break;
                case KindFilter.Mechs: if (!pawn.RaceProps.IsMechanoid) return false; break;
            }
            Pawn_NeedsTracker needs = pawn.needs;
            switch (condition)
            {
                case RuleCondition.Drafted: return pawn.Drafted;
                case RuleCondition.Downed: return pawn.Downed;
                case RuleCondition.Bleeding: return pawn.health?.hediffSet != null && pawn.health.hediffSet.BleedRateTotal > 0.01f;
                case RuleCondition.HealthBelow: return pawn.health?.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent < value;
                case RuleCondition.MoodBelow: return needs?.mood != null && needs.mood.CurLevelPercentage < value;
                case RuleCondition.FoodBelow: return needs?.food != null && needs.food.CurLevelPercentage < value;
                case RuleCondition.RestBelow: return needs?.rest != null && needs.rest.CurLevelPercentage < value;
                case RuleCondition.BreakRisk:
                    return needs?.mood != null && (int)MoodThresholdExtensions.CurrentMoodThresholdFor(pawn) >= Mathf.Clamp(Mathf.RoundToInt(value), 1, 3);
                case RuleCondition.Sick:
                    if (pawn.health?.hediffSet == null) return false;
                    foreach (Hediff h in pawn.health.hediffSet.hediffs)
                    {
                        if (h.def.makesSickThought) return true;
                    }
                    return false;
                case RuleCondition.Idle: return pawn.Spawned && pawn.mindState != null && pawn.mindState.IsIdle;
                case RuleCondition.Sleeping: return pawn.Spawned && !pawn.Awake();
                case RuleCondition.MentalState: return pawn.InMentalState;
                case RuleCondition.Inspired: return pawn.Inspired;
                case RuleCondition.SkillAtLeast:
                {
                    SkillRecord skill = Skill(pawn);
                    return skill != null && !skill.TotallyDisabled && skill.Level >= Mathf.RoundToInt(value);
                }
                case RuleCondition.SkillPassion:
                {
                    SkillRecord skill = Skill(pawn);
                    return skill != null && (int)skill.passion >= Mathf.Clamp(Mathf.RoundToInt(value), 1, 2);
                }
                case RuleCondition.HasTrait:
                {
                    TraitDef trait = defName != null ? DefDatabase<TraitDef>.GetNamedSilentFail(defName) : null;
                    return trait != null && pawn.story?.traits != null && pawn.story.traits.HasTrait(trait);
                }
                case RuleCondition.Slave: return pawn.IsSlaveOfColony;
                case RuleCondition.InBiosculpter: return pawn.ParentHolder is CompBiosculpterPod;
                case RuleCondition.InsideBuilding: return !pawn.Spawned && pawn.SpawnedParentOrMe is Building;
            }
            return false;
        }

        private SkillRecord Skill(Pawn pawn)
        {
            if (pawn.skills == null || defName == null) return null;
            SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(defName);
            return def != null ? pawn.skills.GetSkill(def) : null;
        }

        public string Describe()
        {
            string who = kinds == KindFilter.All ? "" : " (" + kinds.ToString().ToLower() + " only)";
            switch (condition)
            {
                case RuleCondition.HealthBelow: return "Health below " + Pct(value) + who;
                case RuleCondition.MoodBelow: return "Mood below " + Pct(value) + who;
                case RuleCondition.FoodBelow: return "Food below " + Pct(value) + who;
                case RuleCondition.RestBelow: return "Rest below " + Pct(value) + who;
                case RuleCondition.BreakRisk: return BreakName(Mathf.RoundToInt(value)) + " break risk or worse" + who;
                case RuleCondition.SkillAtLeast: return SkillLabel() + " skill " + Mathf.RoundToInt(value) + "+" + who;
                case RuleCondition.SkillPassion: return (Mathf.RoundToInt(value) >= 2 ? "Burning passion" : "Passion") + " for " + SkillLabel() + who;
                case RuleCondition.HasTrait: return "Has trait " + (DefDatabase<TraitDef>.GetNamedSilentFail(defName ?? "")?.degreeDatas?[0]?.label?.CapitalizeFirst() ?? "(choose)") + who;
            }
            return ConditionName(condition) + who;
        }

        private string SkillLabel() => DefDatabase<SkillDef>.GetNamedSilentFail(defName ?? "")?.LabelCap.ToString() ?? "(choose skill)";

        private static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";

        public static string BreakName(int level) => level >= 3 ? "Extreme" : level == 2 ? "Major" : "Minor";

        public static string ConditionName(RuleCondition c)
        {
            switch (c)
            {
                case RuleCondition.Drafted: return "Drafted";
                case RuleCondition.Downed: return "Downed";
                case RuleCondition.Bleeding: return "Bleeding";
                case RuleCondition.HealthBelow: return "Health below...";
                case RuleCondition.MoodBelow: return "Mood below...";
                case RuleCondition.BreakRisk: return "Mental break risk";
                case RuleCondition.FoodBelow: return "Hungry (food below...)";
                case RuleCondition.RestBelow: return "Tired (rest below...)";
                case RuleCondition.Sick: return "Sick";
                case RuleCondition.Idle: return "Idle";
                case RuleCondition.Sleeping: return "Sleeping";
                case RuleCondition.MentalState: return "In a mental state";
                case RuleCondition.Inspired: return "Inspired";
                case RuleCondition.SkillAtLeast: return "Skill at least...";
                case RuleCondition.SkillPassion: return "Passion for a skill";
                case RuleCondition.HasTrait: return "Has a trait";
                case RuleCondition.Slave: return "Is a slave";
                case RuleCondition.InBiosculpter: return "In a biosculpter pod";
                case RuleCondition.InsideBuilding: return "Inside a building (pod, casket...)";
            }
            return c.ToString();
        }
    }

    // Per-save data: which markers the player put on which pawns, plus a short-lived cache of
    // each pawn's markers (hand-assigned + from rules).
    public class MarkerComponent : GameComponent
    {
        private List<PawnMarks> assigned = new List<PawnMarks>();

        private class CacheEntry
        {
            public int tick;
            public int version;
            public readonly List<Marker> markers = new List<Marker>();
        }

        private readonly Dictionary<Pawn, CacheEntry> cache = new Dictionary<Pawn, CacheEntry>();

        // Bumped whenever markers or rules change, so cached results are rebuilt.
        public static int Version;

        public static MarkerComponent Instance => Current.Game?.GetComponent<MarkerComponent>();

        public MarkerComponent(Game game) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref assigned, "assigned", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (assigned == null) assigned = new List<PawnMarks>();
                assigned.RemoveAll(a => a == null || a.pawn == null);
            }
        }

        public bool Has(Pawn pawn, int markerId)
        {
            PawnMarks pm = assigned.Find(a => a.pawn == pawn);
            return pm != null && pm.ids.Contains(markerId);
        }

        public void Set(Pawn pawn, int markerId, bool on)
        {
            PawnMarks pm = assigned.Find(a => a.pawn == pawn);
            if (pm == null)
            {
                if (!on) return;
                pm = new PawnMarks { pawn = pawn };
                assigned.Add(pm);
            }
            if (on && !pm.ids.Contains(markerId)) pm.ids.Add(markerId);
            if (!on) pm.ids.Remove(markerId);
            if (pm.ids.Count == 0) assigned.Remove(pm);
            Version++;
        }

        public void Clear(Pawn pawn)
        {
            assigned.RemoveAll(a => a.pawn == pawn);
            Version++;
        }

        // Markers to show for this pawn, refreshed about twice a second of game time.
        public List<Marker> MarkersFor(Pawn pawn)
        {
            int now = Find.TickManager.TicksGame;
            if (!cache.TryGetValue(pawn, out CacheEntry entry))
            {
                entry = new CacheEntry { tick = int.MinValue };
                cache[pawn] = entry;
            }
            if (entry.version != Version || now - entry.tick >= 30 || now < entry.tick)
            {
                entry.tick = now;
                entry.version = Version;
                Rebuild(pawn, entry.markers);
                // Settings list order is the priority order everywhere.
                List<Marker> order = RimWorldReplicaMod.Settings.markers;
                entry.markers.Sort((a, b) => order.IndexOf(a).CompareTo(order.IndexOf(b)));
            }
            return entry.markers;
        }

        private void Rebuild(Pawn pawn, List<Marker> into)
        {
            into.Clear();
            ReplicaSettings s = RimWorldReplicaMod.Settings;
            PawnMarks pm = assigned.Find(a => a.pawn == pawn);
            if (pm != null)
            {
                foreach (int id in pm.ids)
                {
                    Marker m = s.MarkerById(id);
                    if (m != null && !into.Contains(m)) into.Add(m);
                }
            }
            if (pawn.Dead) return;
            foreach (MarkerRule rule in s.markerRules)
            {
                Marker m = s.MarkerById(rule.markerId);
                if (m == null || into.Contains(m)) continue;
                try
                {
                    if (rule.Matches(pawn)) into.Add(m);
                }
                catch
                {
                    // A rule should never break drawing; skip it for this pawn.
                }
            }
        }

        public override void GameComponentTick()
        {
            // Forget pawns that are gone, now and then.
            if (Find.TickManager.TicksGame % 2500 == 0)
            {
                var gone = new List<Pawn>();
                foreach (Pawn p in cache.Keys)
                {
                    if (p.Destroyed && !p.Dead) gone.Add(p);
                }
                foreach (Pawn p in gone) cache.Remove(p);
            }
        }
    }

    public class PawnMarks : IExposable
    {
        public Pawn pawn;
        public List<int> ids = new List<int>();

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Collections.Look(ref ids, "ids", LookMode.Value);
            if (ids == null) ids = new List<int>();
        }
    }
}
