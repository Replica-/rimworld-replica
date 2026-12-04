using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    public class Dialog_ShuttleMission : Window
    {
        private readonly CompShuttleMission comp;
        private Vector2 crewScroll, supplyScroll;
        private readonly Dictionary<SupplyEntry, string> countBuffers = new Dictionary<SupplyEntry, string>();

        public override Vector2 InitialSize => new Vector2(860f, 640f);

        public Dialog_ShuttleMission(CompShuttleMission comp)
        {
            this.comp = comp;
            doCloseX = true;
            doCloseButton = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            forcePause = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Mission: " + comp.parent.LabelCap);
            Text.Font = GameFont.Small;

            Rect body = new Rect(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f - 50f);
            Rect left = body.LeftPart(0.42f).ContractedBy(4f);
            Rect right = body.RightPart(0.58f).ContractedBy(4f);
            DoCrew(left);
            DoSupplies(right);

            Rect bottom = new Rect(inRect.x, inRect.yMax - 40f, inRect.width, 40f);
            Rect toggle = bottom.LeftPart(0.5f);
            Widgets.CheckboxLabeled(new Rect(toggle.x, toggle.y + 8f, toggle.width - 20f, 24f),
                "Crew may take supplies from this shuttle", ref comp.crewMayUseSupplies);
            TooltipHandler.TipRegion(toggle, "While on the same map as the shuttle, its crew take food, medicine (and other \"carry in inventory\" items) and scheduled drugs from it when they need them. See Mod Settings for details.");

            Rect loadBtn = new Rect(bottom.xMax - 330f, bottom.y, 160f, 40f);
            if (Widgets.ButtonText(loadBtn, "Load now"))
            {
                comp.LoadMission();
                Close();
            }
            if (Widgets.ButtonText(new Rect(bottom.xMax - 160f, bottom.y, 160f, 40f), "Close"))
            {
                Close();
            }
        }

        // ---- Crew ----

        private IEnumerable<Pawn> Candidates()
        {
            var seen = new HashSet<Pawn>();
            foreach (Pawn p in comp.crew)
            {
                if (seen.Add(p)) yield return p;
            }
            foreach (Thing t in comp.Transporter.innerContainer)
            {
                if (t is Pawn p && seen.Add(p)) yield return p;
            }
            Map map = comp.parent.MapHeld;
            if (map == null) yield break;
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned.OrderBy(x => x.LabelShort))
            {
                if (seen.Add(p)) yield return p;
            }
            foreach (Pawn p in map.mapPawns.SpawnedColonyMechs.OrderBy(x => x.LabelShort))
            {
                if (seen.Add(p)) yield return p;
            }
            foreach (Pawn p in map.mapPawns.SpawnedColonyAnimals.OrderBy(x => x.LabelShort))
            {
                if (seen.Add(p)) yield return p;
            }
        }

        private void DoCrew(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 30f), "Crew (" + comp.crew.Count + ")");
            Text.Font = GameFont.Small;
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(inner.x, inner.y + 30f, inner.width, 22f), "Tick who goes on this mission.");
            GUI.color = Color.white;

            List<Pawn> pawns = Candidates().ToList();
            Rect outRect = new Rect(inner.x, inner.y + 56f, inner.width, inner.height - 56f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, pawns.Count * 32f);
            Widgets.BeginScrollView(outRect, ref crewScroll, view);
            float y = 0f;
            foreach (Pawn p in pawns)
            {
                Rect row = new Rect(0f, y, view.width, 30f);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(row.x, row.y + 1f, 28f, 28f), p);
                string label = p.LabelShortCap;
                if (comp.IsAboard(p)) label += "  (aboard)";
                else if (p.Dead) label += "  (dead)";
                bool on = comp.crew.Contains(p);
                bool was = on;
                Widgets.CheckboxLabeled(new Rect(row.x + 34f, row.y + 3f, row.width - 34f, 24f), label, ref on);
                if (on != was)
                {
                    if (on) comp.crew.Add(p);
                    else comp.crew.Remove(p);
                }
                y += 32f;
            }
            Widgets.EndScrollView();
        }

        // ---- Supplies ----

        private void DoSupplies(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width - 150f, 30f), "Supplies");
            Text.Font = GameFont.Small;
            if (Widgets.ButtonText(new Rect(inner.xMax - 140f, inner.y, 140f, 28f), "+ Add supply"))
            {
                Find.WindowStack.Add(new Dialog_PickSupply(comp.parent.MapHeld, def =>
                {
                    if (comp.SupplyFor(def) == null) comp.supplies.Add(new SupplyEntry { def = def, count = DefaultCount(def) });
                }));
            }
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(inner.x, inner.y + 30f, inner.width, 22f), "How many of each to keep in the shuttle.   Aboard / in storage");
            GUI.color = Color.white;

            Map map = comp.parent.MapHeld;
            Rect outRect = new Rect(inner.x, inner.y + 56f, inner.width, inner.height - 56f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, comp.supplies.Count * 34f);
            Widgets.BeginScrollView(outRect, ref supplyScroll, view);
            float y = 0f;
            SupplyEntry remove = null;
            foreach (SupplyEntry s in comp.supplies)
            {
                Rect row = new Rect(0f, y, view.width, 32f);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.DefIcon(new Rect(row.x, row.y + 2f, 28f, 28f), s.def);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(row.x + 34f, row.y, 170f, 32f), s.def.LabelCap.Truncate(170f));

                if (!countBuffers.TryGetValue(s, out string buf)) buf = s.count.ToString();
                Widgets.TextFieldNumeric(new Rect(row.x + 210f, row.y + 4f, 60f, 24f), ref s.count, ref buf, 0f, 99999f);
                countBuffers[s] = buf;

                int aboard = comp.CountAboard(s.def);
                int onMap = map == null ? 0 : map.resourceCounter.GetCount(s.def);
                GUI.color = aboard >= s.count ? new Color(0.6f, 0.9f, 0.6f) : Color.white;
                Widgets.Label(new Rect(row.x + 280f, row.y, 110f, 32f), aboard + " / " + onMap);
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;

                if (Widgets.ButtonImage(new Rect(row.xMax - 24f, row.y + 6f, 20f, 20f), TexButton.Delete, true, "Remove"))
                {
                    remove = s;
                }
                y += 34f;
            }
            Widgets.EndScrollView();
            if (remove != null)
            {
                comp.supplies.Remove(remove);
                countBuffers.Remove(remove);
            }
        }

        private static int DefaultCount(ThingDef def)
        {
            if (def.IsMedicine) return 10;
            if (def.IsNutritionGivingIngestible) return def.ingestible.preferability >= FoodPreferability.MealAwful ? 20 : 50;
            if (def.IsDrug) return 5;
            return Mathf.Max(1, Mathf.Min(def.stackLimit, 10));
        }
    }

    // Searchable list of items to add as a supply: items on the map first, then everything else.
    public class Dialog_PickSupply : Window
    {
        private readonly Map map;
        private readonly System.Action<ThingDef> onPick;
        private string search = "";
        private Vector2 scroll;
        private static List<ThingDef> allItems;

        public override Vector2 InitialSize => new Vector2(460f, 620f);

        public Dialog_PickSupply(Map map, System.Action<ThingDef> onPick)
        {
            this.map = map;
            this.onPick = onPick;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            if (allItems == null)
            {
                allItems = DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.category == ThingCategory.Item && d.EverHaulable && !d.IsCorpse && !d.destroyOnDrop && d.BaseMarketValue > 0f)
                    .OrderBy(d => d.label).ToList();
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Add a supply");
            Text.Font = GameFont.Small;
            search = Widgets.TextField(new Rect(inRect.x, inRect.y + 38f, inRect.width, 28f), search);

            string s = search.Trim().ToLowerInvariant();
            var list = allItems.Where(d => s.Length == 0 || d.label.ToLowerInvariant().Contains(s))
                .Select(d => (def: d, count: map == null ? 0 : map.resourceCounter.GetCount(d)))
                .OrderByDescending(x => x.count > 0).ThenBy(x => x.def.label).ToList();

            Rect outRect = new Rect(inRect.x, inRect.y + 74f, inRect.width, inRect.height - 74f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, list.Count * 30f);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y = 0f;
            foreach (var (def, count) in list)
            {
                Rect row = new Rect(0f, y, view.width, 28f);
                if (y + 28f >= scroll.y && y <= scroll.y + outRect.height)
                {
                    Widgets.DrawHighlightIfMouseover(row);
                    Widgets.DefIcon(new Rect(row.x, row.y + 2f, 24f, 24f), def);
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(row.x + 30f, row.y, row.width - 100f, 28f), def.LabelCap);
                    GUI.color = count > 0 ? Color.white : ColoredText.SubtleGrayColor;
                    Widgets.Label(new Rect(row.xMax - 70f, row.y, 70f, 28f), count > 0 ? count + " here" : "none here");
                    GUI.color = Color.white;
                    Text.Anchor = TextAnchor.UpperLeft;
                    if (Widgets.ButtonInvisible(row))
                    {
                        onPick(def);
                        Close();
                    }
                }
                y += 30f;
            }
            Widgets.EndScrollView();
        }
    }
}
