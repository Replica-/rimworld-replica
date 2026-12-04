using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // What the colony's wealth is made of: items, buildings, floors and pawns, each broken down
    // by kind and sorted by value. Raid point mode counts buildings and floors at half, as raids do.
    public class Dialog_Wealth : Window
    {
        private enum Category { Items, Buildings, Floors, Pawns }

        private class Row
        {
            public string label;
            public ThingDef icon;
            public TerrainDef terrainIcon;
            public Pawn pawn;
            public int count;
            public float value;
        }

        private readonly Map map;
        private Category tab = Category.Items;
        private readonly Dictionary<Category, List<Row>> rows = new Dictionary<Category, List<Row>>();
        private readonly Dictionary<Category, float> totals = new Dictionary<Category, float>();
        private Vector2 scroll;

        public override Vector2 InitialSize => new Vector2(560f, 680f);

        public Dialog_Wealth(Map map)
        {
            this.map = map;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = false;
            draggable = true;
            Recount();
        }

        private static float Factor(Category c) =>
            RimWorldReplicaHudEditorMod.Settings.wealthRaidPoints && (c == Category.Buildings || c == Category.Floors) ? 0.5f : 1f;

        private void Recount()
        {
            rows.Clear();
            totals.Clear();
            if (map == null) return;

            // Items, as the game counts them: anything haulable, on the map or carried, that isn't in fog.
            var things = new List<Thing>();
            ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.HaulableEver), things, false, WealthWatcher.WealthItemsFilter);
            rows[Category.Items] = things
                .Where(t => t.SpawnedOrAnyParentSpawned && !t.PositionHeld.Fogged(map))
                .GroupBy(t => t.def)
                .Select(g => new Row { label = g.Key.LabelCap, icon = g.Key, count = g.Sum(t => t.stackCount), value = g.Sum(t => t.MarketValue * t.stackCount) })
                .ToList();

            rows[Category.Buildings] = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial)
                .Where(t => t.Faction == Faction.OfPlayer)
                .GroupBy(t => t.def)
                .Select(g => new Row { label = g.Key.LabelCap, icon = g.Key, count = g.Count(), value = g.Sum(t => t.GetStatValue(StatDefOf.MarketValueIgnoreHp)) })
                .ToList();

            var floors = new Dictionary<TerrainDef, Row>();
            TerrainGrid grid = map.terrainGrid;
            foreach (IntVec3 c in map.AllCells)
            {
                TerrainDef top = grid.TopTerrainAt(c);
                if (top != null && !c.Fogged(map)) AddFloor(floors, top);
                TerrainDef foundation = grid.FoundationAt(c);
                if (foundation != null) AddFloor(floors, foundation);
            }
            rows[Category.Floors] = floors.Values.Where(r => r.value > 0f).ToList();

            rows[Category.Pawns] = map.mapPawns.PawnsInFaction(Faction.OfPlayer)
                .Where(p => !p.IsQuestLodger())
                .Select(p => new Row { label = p.LabelShortCap + ", " + p.KindLabel, pawn = p, count = 1, value = p.MarketValue * (p.IsSlave ? 0.75f : 1f) })
                .ToList();

            foreach (Category c in rows.Keys.ToList())
            {
                rows[c] = rows[c].OrderByDescending(r => r.value).ToList();
                totals[c] = rows[c].Sum(r => r.value);
            }
        }

        private static void AddFloor(Dictionary<TerrainDef, Row> floors, TerrainDef t)
        {
            if (!floors.TryGetValue(t, out Row row))
            {
                row = new Row { label = t.LabelCap, terrainIcon = t };
                floors[t] = row;
            }
            row.count++;
            row.value += t.GetStatValueAbstract(StatDefOf.MarketValue);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Colony wealth");
            Text.Font = GameFont.Small;
            float y = inRect.y + 38f;

            bool raid = RimWorldReplicaHudEditorMod.Settings.wealthRaidPoints;
            float total = totals.Sum(kv => kv.Value * Factor(kv.Key));
            Widgets.Label(new Rect(inRect.x, y, inRect.width - 200f, 24f),
                (raid ? "Counted towards raids: " : "Total: ") + total.ToStringMoney());
            Rect raidBox = new Rect(inRect.xMax - 190f, y, 190f, 24f);
            Widgets.CheckboxLabeled(raidBox, "Raid point mode", ref RimWorldReplicaHudEditorMod.Settings.wealthRaidPoints);
            TooltipHandler.TipRegion(raidBox, "Raids are sized from your wealth, but buildings and floors only count at half. With this on, the totals and bars use what raids actually count.");
            y += 30f;

            // Category tabs with their share.
            var tabs = new List<TabRecord>();
            foreach (Category c in new[] { Category.Items, Category.Buildings, Category.Floors, Category.Pawns })
            {
                Category local = c;
                float v = (totals.TryGetValue(c, out float t) ? t : 0f) * Factor(c);
                tabs.Add(new TabRecord(c + " " + v.ToStringMoney(), () => { tab = local; scroll = Vector2.zero; }, tab == c));
            }
            Rect body = new Rect(inRect.x, y + 32f, inRect.width, inRect.yMax - y - 32f - 50f);
            TabDrawer.DrawTabs(body, tabs);
            Widgets.DrawMenuSection(body);

            // Share bar across all categories.
            Rect inner = body.ContractedBy(8f);
            Rect share = new Rect(inner.x, inner.y, inner.width, 10f);
            float sx = share.x;
            Color[] cols = { new Color(0.4f, 0.7f, 0.95f), new Color(0.9f, 0.65f, 0.3f), new Color(0.6f, 0.5f, 0.4f), new Color(0.5f, 0.85f, 0.5f) };
            int ci = 0;
            foreach (Category c in new[] { Category.Items, Category.Buildings, Category.Floors, Category.Pawns })
            {
                float v = (totals.TryGetValue(c, out float t) ? t : 0f) * Factor(c);
                float w = total > 0f ? share.width * v / total : 0f;
                Widgets.DrawBoxSolid(new Rect(sx, share.y, w, share.height), cols[ci++]);
                sx += w;
            }

            List<Row> list = rows.TryGetValue(tab, out List<Row> l) ? l : new List<Row>();
            float factor = Factor(tab);
            float max = list.Count > 0 ? list[0].value : 1f;
            Rect outRect = new Rect(inner.x, share.yMax + 8f, inner.width, inner.yMax - share.yMax - 8f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, list.Count * 26f);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            for (int i = 0; i < list.Count; i++)
            {
                Row row = list[i];
                Rect r = new Rect(0f, i * 26f, view.width, 24f);
                if (r.yMax < scroll.y || r.y > scroll.y + outRect.height) continue;
                if (i % 2 == 1) Widgets.DrawLightHighlight(r);
                Widgets.DrawBoxSolid(new Rect(r.x + 28f, r.yMax - 4f, (r.width - 28f) * row.value / Mathf.Max(1f, max), 3f), cols[(int)tab]);
                Rect icon = new Rect(r.x, r.y, 24f, 24f);
                if (row.pawn != null) Widgets.ThingIcon(icon, row.pawn);
                else if (row.icon != null) Widgets.DefIcon(icon, row.icon);
                else if (row.terrainIcon != null) Widgets.DefIcon(icon, row.terrainIcon);
                Text.Anchor = TextAnchor.MiddleLeft;
                string count = tab == Category.Pawns ? "" : tab == Category.Floors ? " (" + row.count + " tiles)" : " x" + row.count;
                Widgets.Label(new Rect(r.x + 30f, r.y, r.width - 140f, r.height), (row.label + count).Truncate(r.width - 140f));
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(r.xMax - 110f, r.y, 110f, r.height), (row.value * factor).ToStringMoney());
                Text.Anchor = TextAnchor.UpperLeft;
                if (Mouse.IsOver(r))
                {
                    Widgets.DrawHighlight(r);
                    float colonyTotal = total > 0f ? row.value * factor / total : 0f;
                    TooltipHandler.TipRegion(r, row.label + ": " + (row.value * factor).ToStringMoney() + " (" + colonyTotal.ToStringPercent("0.0") + " of the total)");
                }
            }
            Widgets.EndScrollView();

            if (Widgets.ButtonText(new Rect(inRect.x, inRect.yMax - 40f, 120f, 36f), "Recount"))
            {
                Recount();
            }
        }
    }
}
