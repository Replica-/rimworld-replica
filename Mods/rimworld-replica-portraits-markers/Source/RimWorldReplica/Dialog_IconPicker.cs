using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplica
{
    // Pick a marker icon from the game's own art: UI symbols and item/building icons.
    public class Dialog_IconPicker : Window
    {
        private enum Category { Icons, Symbols, Weapons, Medical, Food, Apparel, Items, Buildings, Animals }

        private readonly Action<string> onPick;
        private Category category = Category.Icons;
        private string search = "";
        private Vector2 scroll;
        private List<(string key, Texture2D tex, string label)> cached;
        private Category cachedFor;
        private string cachedSearch;

        public override Vector2 InitialSize => new Vector2(760f, 620f);

        public Dialog_IconPicker(Action<string> onPick)
        {
            this.onPick = onPick;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Choose an icon");
            Text.Font = GameFont.Small;
            if (category == Category.Icons)
            {
                GUI.color = Color.gray;
                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(new Rect(inRect.x, inRect.y + 8f, inRect.width - 40f, 24f), "Icons: game-icons.net (CC BY 3.0). Colour them with the marker's icon colour.");
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            Rect tabs = new Rect(inRect.x, inRect.y + 40f, inRect.width, 30f);
            Array cats = Enum.GetValues(typeof(Category));
            float w = tabs.width / cats.Length;
            for (int i = 0; i < cats.Length; i++)
            {
                var c = (Category)cats.GetValue(i);
                Rect b = new Rect(tabs.x + i * w, tabs.y, w - 3f, tabs.height);
                if (c == category) Widgets.DrawHighlightSelected(b);
                if (Widgets.ButtonText(b, c.ToString(), drawBackground: c != category))
                {
                    category = c;
                    scroll = Vector2.zero;
                }
            }

            Rect searchRect = new Rect(inRect.x, tabs.yMax + 8f, 300f, 28f);
            search = Widgets.TextField(searchRect, search);
            if (search.NullOrEmpty())
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(searchRect.x + 6f, searchRect.y + 3f, 200f, 24f), "Search...");
                GUI.color = Color.white;
            }

            List<(string key, Texture2D tex, string label)> icons = Icons();
            Rect outRect = new Rect(inRect.x, searchRect.yMax + 8f, inRect.width, inRect.yMax - searchRect.yMax - 8f);
            const float cell = 52f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((outRect.width - 16f) / cell));
            Rect view = new Rect(0f, 0f, outRect.width - 16f, Mathf.Ceil(icons.Count / (float)perRow) * cell);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            for (int i = 0; i < icons.Count; i++)
            {
                Rect r = new Rect((i % perRow) * cell, (i / perRow) * cell, cell - 4f, cell - 4f);
                if (r.yMax < scroll.y || r.y > scroll.y + outRect.height) continue;
                Widgets.DrawBoxSolid(r, new Color(0.1f, 0.1f, 0.1f, 0.8f));
                Widgets.DrawHighlightIfMouseover(r);
                GUI.DrawTexture(r.ContractedBy(6f), icons[i].tex, ScaleMode.ScaleToFit);
                TooltipHandler.TipRegion(r, icons[i].label);
                if (Widgets.ButtonInvisible(r))
                {
                    SoundDefOf.Click.PlayOneShotOnCamera();
                    onPick(icons[i].key);
                    Close();
                }
            }
            Widgets.EndScrollView();
        }

        private List<(string key, Texture2D tex, string label)> Icons()
        {
            if (cached != null && cachedFor == category && cachedSearch == search) return cached;
            cachedFor = category;
            cachedSearch = search;
            cached = new List<(string, Texture2D, string)>();
            string q = search.ToLowerInvariant();

            if (category == Category.Icons)
            {
                foreach (string name in RimWorldReplica.Icons.Library)
                {
                    string label = name.Replace('-', ' ');
                    if (q.Length > 0 && !label.Contains(q)) continue;
                    Texture2D tex = RimWorldReplica.Icons.TryTex(RimWorldReplica.Icons.LibraryPath + name);
                    if (tex != null) cached.Add((RimWorldReplica.Icons.LibraryKey(name), tex, label));
                }
                return cached;
            }

            if (category == Category.Symbols)
            {
                foreach (string path in RimWorldReplica.Icons.SymbolPaths)
                {
                    Texture2D tex = RimWorldReplica.Icons.TryTex(path);
                    string label = path.Substring(path.LastIndexOf('/') + 1);
                    if (tex != null && (q.Length == 0 || label.ToLowerInvariant().Contains(q)))
                    {
                        cached.Add(("tex:" + path, tex, label));
                    }
                }
                return cached;
            }

            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!InCategory(def)) continue;
                Texture2D tex = def.uiIcon;
                if (tex == null || tex == BaseContent.BadTex) continue;
                string label = def.LabelCap.ToString();
                if (q.Length > 0 && !label.ToLowerInvariant().Contains(q)) continue;
                cached.Add(("def:" + def.defName, tex, label));
            }
            cached.SortBy(c => c.label);
            return cached;
        }

        private bool InCategory(ThingDef def)
        {
            switch (category)
            {
                case Category.Weapons: return def.IsWeapon && def.category == ThingCategory.Item;
                case Category.Medical: return def.IsMedicine || def.IsDrug;
                case Category.Food: return def.IsNutritionGivingIngestible && !def.IsDrug && def.category == ThingCategory.Item;
                case Category.Apparel: return def.IsApparel;
                case Category.Items:
                    return def.category == ThingCategory.Item && !def.IsWeapon && !def.IsApparel && !def.IsMedicine
                        && !def.IsDrug && !def.IsNutritionGivingIngestible && !def.IsCorpse;
                case Category.Buildings: return def.category == ThingCategory.Building && def.designationCategory != null;
                case Category.Animals: return def.category == ThingCategory.Pawn && def.race != null && (def.race.Animal || def.race.IsMechanoid);
            }
            return false;
        }
    }
}
