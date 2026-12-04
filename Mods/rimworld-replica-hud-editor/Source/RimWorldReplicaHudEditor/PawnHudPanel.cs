using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // A compact pawn readout beside the inspect pane: health, needs, warnings, what they're
    // doing, their schedule, outfit and area, and skills. Movable in HUD edit mode.
    public static class PawnHudPanel
    {
        public static Rect? LastRect;

        private const float Width = 250f;
        private const float Line = 18f;
        private const float Pad = 6f;

        private static readonly Color Good = new Color(0.35f, 0.75f, 0.35f);
        private static readonly Color Okay = new Color(0.85f, 0.75f, 0.25f);
        private static readonly Color Bad = new Color(0.85f, 0.3f, 0.25f);
        private static readonly Color Dim = new Color(0.7f, 0.7f, 0.7f);
        private static readonly Color Warn = new Color(1f, 0.45f, 0.35f);

        private static Pawn Selected()
        {
            if (Find.MainTabsRoot.OpenTab != MainButtonDefOf.Inspect) return null;
            return Find.Selector.NumSelected == 1 ? Find.Selector.SingleSelectedThing as Pawn : null;
        }

        public static void OnGUI()
        {
            LastRect = null;
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            if (!s.pawnHud) return;
            Pawn pawn = Selected();
            if (pawn == null || pawn.Dead) return;

            var lines = new List<System.Action<Rect>>();
            float height = Pad * 2f + 24f + Line;
            Build(pawn, s, lines, ref height);

            var inspect = Find.WindowStack.WindowOfType<MainTabWindow_Inspect>();
            float paneWidth = inspect != null ? InspectPaneUtility.PaneWidthFor(inspect) : 432f;
            Rect home = new Rect(paneWidth + 2f, UI.screenHeight - 35f - height, Width, height);
            LastRect = home;
            ElementLayout layout = s.Layout(Hud.PawnHud);
            if (layout.hidden) return;
            Rect r = new Rect(home.position + layout.offset, home.size);

            Find.WindowStack.ImmediateWindow(0x52504855, r, WindowLayer.GameUI, () =>
            {
                Theme.DrawHudPanel(r.AtZero());
                Rect inner = r.AtZero().ContractedBy(Pad);
                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), pawn.LabelShortCap.Truncate(inner.width));
                Text.Font = GameFont.Tiny;
                GUI.color = Dim;
                Widgets.Label(new Rect(inner.x, inner.y + 22f, inner.width, Line), Subtitle(pawn).Truncate(inner.width));
                GUI.color = Color.white;
                float y = inner.y + 22f + Line;
                foreach (var line in lines)
                {
                    line(new Rect(inner.x, y, inner.width, Line));
                    y += Line;
                }
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }, doBackground: false, absorbInputAroundWindow: false, shadowAlpha: 0f);
        }

        private static string Subtitle(Pawn p)
        {
            var parts = new List<string>();
            if (p.RaceProps.Humanlike) parts.Add(p.gender.GetLabel(p.RaceProps.Animal).CapitalizeFirst());
            parts.Add(p.KindLabel.CapitalizeFirst());
            if (p.ageTracker != null) parts.Add("age " + p.ageTracker.AgeBiologicalYears);
            if (p.Faction != null && p.Faction != Faction.OfPlayer) parts.Add(p.Faction.Name);
            else if (p.IsPrisonerOfColony) parts.Add("prisoner");
            else if (p.IsSlaveOfColony) parts.Add("slave");
            return string.Join(", ", parts);
        }

        private static void Build(Pawn p, UiSettings s, List<System.Action<Rect>> lines, ref float height)
        {
            void Add(System.Action<Rect> a) { lines.Add(a); }

            // Health
            float health = p.health.summaryHealth.SummaryHealthPercent;
            Add(r => Bar(r, "Health", health, health > 0.75f ? Good : health > 0.4f ? Okay : Bad, null, health.ToStringPercent()));

            // Warnings
            float bleed = p.health.hediffSet.BleedRateTotal;
            if (bleed > 0.01f)
            {
                int ticks = HealthUtility.TicksUntilDeathDueToBloodLoss(p);
                string text = "Bleeding " + bleed.ToStringPercent() + "/day"
                    + (ticks < 60000 * 2 ? ", death in " + ticks.ToStringTicksToPeriod(true, true, true, false) : "");
                Add(r => Note(r, text, Warn));
            }
            if (p.health.HasHediffsNeedingTend())
            {
                Add(r => Note(r, "Needs tending", Warn));
            }
            if (p.Downed) Add(r => Note(r, "Downed", Warn));
            if (p.InMentalState)
            {
                string m = p.MentalStateDef.label.CapitalizeFirst();
                Add(r => Note(r, "Mental state: " + m, Warn));
            }

            // Needs
            Need_Mood mood = p.needs?.mood;
            if (mood != null)
            {
                var breaker = p.mindState?.mentalBreaker;
                float[] marks = breaker != null
                    ? new[] { breaker.BreakThresholdExtreme, breaker.BreakThresholdMajor, breaker.BreakThresholdMinor }
                    : null;
                float level = mood.CurLevelPercentage;
                Color c = breaker == null ? Good
                    : level < breaker.BreakThresholdMajor ? Bad
                    : level < breaker.BreakThresholdMinor ? Okay : Good;
                Add(r => Bar(r, "Mood", level, c, marks, level.ToStringPercent()));
                if (breaker != null && !p.InMentalState && level < breaker.BreakThresholdMinor)
                {
                    string risk = level < breaker.BreakThresholdExtreme ? "extreme" : level < breaker.BreakThresholdMajor ? "major" : "minor";
                    Add(r => Note(r, "Mental break risk: " + risk, level < breaker.BreakThresholdMajor ? Warn : Okay));
                }
            }
            AddNeed(lines, "Food", p.needs?.food);
            AddNeed(lines, "Rest", p.needs?.rest);
            AddNeed(lines, "Recreation", p.needs?.joy);
            AddNeed(lines, "Energy", p.needs?.energy);
            AddNeed(lines, "Suppression", p.needs?.TryGetNeed<Need_Suppression>());

            // Activity and assignments
            string report = null;
            try { report = p.jobs?.curDriver?.GetReport(); } catch { }
            if (!report.NullOrEmpty())
            {
                string rep = report.CapitalizeFirst();
                Add(r => Note(r, rep, Color.white, rep));
            }
            if (p.IsColonistPlayerControlled || p.IsColonyMech)
            {
                var parts = new List<string>();
                if (p.timetable != null) parts.Add(p.timetable.CurrentAssignment.LabelCap);
                if (p.outfits?.CurrentApparelPolicy != null) parts.Add(p.outfits.CurrentApparelPolicy.label);
                if (p.foodRestriction?.CurrentFoodPolicy != null) parts.Add(p.foodRestriction.CurrentFoodPolicy.label);
                Area area = p.playerSettings?.AreaRestrictionInPawnCurrentMap;
                parts.Add(area != null ? area.Label : "Unrestricted");
                string a = string.Join(" · ", parts);
                Add(r => Note(r, a, Dim, "Schedule now · outfit · food policy · allowed area"));
            }

            // Skills, two columns
            if (s.pawnHudSkills && p.skills != null)
            {
                List<SkillRecord> skills = p.skills.skills;
                for (int i = 0; i < skills.Count; i += 2)
                {
                    SkillRecord a = skills[i];
                    SkillRecord b = i + 1 < skills.Count ? skills[i + 1] : null;
                    Add(r =>
                    {
                        Skill(r.LeftHalf(), a);
                        if (b != null) Skill(r.RightHalf(), b);
                    });
                }
            }

            height += lines.Count * Line;
        }

        private static void AddNeed(List<System.Action<Rect>> lines, string label, Need need)
        {
            if (need == null) return;
            float v = need.CurLevelPercentage;
            lines.Add(r => Bar(r, label, v, v > 0.5f ? Good : v > 0.25f ? Okay : Bad, null, v.ToStringPercent()));
        }

        private static void Bar(Rect r, string label, float fill, Color color, float[] marks, string value)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x, r.y, 80f, r.height), label);
            Rect bar = new Rect(r.x + 80f, r.y + 4f, r.width - 80f - 40f, r.height - 8f);
            Widgets.DrawBoxSolid(bar, new Color(0f, 0f, 0f, 0.4f));
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(fill), bar.height), color);
            if (marks != null)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.8f);
                foreach (float m in marks)
                {
                    if (m > 0f) Widgets.DrawLineVertical(bar.x + bar.width * m, bar.y, bar.height);
                }
                GUI.color = Color.white;
            }
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(r.xMax - 40f, r.y, 40f, r.height), value);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void Note(Rect r, string text, Color color, string tip = null)
        {
            GUI.color = color;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(r, text.Truncate(r.width));
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            if (tip != null) TooltipHandler.TipRegion(r, tip);
        }

        private static void Skill(Rect r, SkillRecord sk)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            if (sk.TotallyDisabled)
            {
                GUI.color = new Color(0.45f, 0.45f, 0.45f);
                Widgets.Label(r, sk.def.skillLabel.CapitalizeFirst() + " -");
            }
            else
            {
                string passion = sk.passion == Passion.Major ? " ++" : sk.passion == Passion.Minor ? " +" : "";
                GUI.color = sk.Level >= 10 ? Good : sk.Level >= 5 ? Color.white : Dim;
                Widgets.Label(new Rect(r.x, r.y, r.width - 34f, r.height), sk.def.skillLabel.CapitalizeFirst().Truncate(r.width - 36f));
                GUI.color = sk.passion != Passion.None ? new Color(1f, 0.8f, 0.3f) : Color.white;
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(r.xMax - 36f, r.y, 32f, r.height), sk.Level + passion);
            }
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }
    }
}
