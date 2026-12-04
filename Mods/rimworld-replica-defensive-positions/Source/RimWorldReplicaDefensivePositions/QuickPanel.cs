using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplicaDefensivePositions
{
    public enum PanelPlace { BelowColonistBar, TopLeft }

    // Always-visible position set buttons: by default a row centred under the colonist bar,
    // or a column in the top-left corner. Click a set to man it, right-click for more;
    // "Save positions" appears while pawns are selected.
    public static class QuickPanel
    {
        private const float RowHeight = 26f;
        private const float Gap = 4f;
        private const float LabelSpace = 22f; // the pawn names under the portraits

        private class Item
        {
            public string label;
            public Texture2D icon;
            public string tip;
            public PositionSet set;   // null = the Save positions button
            public float width;
        }

        public static void Draw(DefensivePositionsComponent comp)
        {
            DefensivePositionsSettings s = RimWorldReplicaDefensivePositionsMod.Settings;
            List<Pawn> selected = PositionsMenu.SelectedPositionPawns();
            if (comp.sets.Count == 0 && selected.Count == 0) return;

            Text.Font = GameFont.Small;
            var items = new List<Item>();
            for (int i = 0; i < comp.sets.Count; i++)
            {
                PositionSet set = comp.sets[i];
                items.Add(new Item
                {
                    label = set.name,
                    icon = DPTextures.Man,
                    set = set,
                    tip = "Man \"" + set.name + "\" (" + set.Summary + "): draft them and send them to their positions."
                        + (i < 5 ? "\nHotkey: Options > Keyboard, \"man position set " + (i + 1) + "\"." : "")
                        + "\n\nRight-click: release, update or manage.",
                });
            }
            if (selected.Count > 0)
            {
                items.Add(new Item
                {
                    label = "Save positions (" + selected.Count + ")",
                    icon = DPTextures.Save,
                    tip = "Save where the selected pawns are standing as a new position set, or update an existing one.",
                });
            }
            foreach (Item it in items)
            {
                it.width = Mathf.Min(200f, Text.CalcSize(it.label).x + 38f);
            }

            List<Rect> rects = s.panelPlace == PanelPlace.BelowColonistBar && TryBelowBar(items, s, out List<Rect> below)
                ? below
                : Column(items, s);

            for (int i = 0; i < items.Count; i++)
            {
                DrawItem(comp, items[i], rects[i]);
            }
            foreach (Rect r in rects) GenUI.AbsorbClicksInRect(r);
        }

        // A centred row (wrapping if needed) just under the lowest colonist bar portraits.
        private static bool TryBelowBar(List<Item> items, DefensivePositionsSettings s, out List<Rect> rects)
        {
            rects = null;
            ColonistBar bar = Find.ColonistBar;
            if (bar == null || !Find.PlaySettings.showColonistBar) return false;
            List<Vector2> locs = bar.DrawLocs;
            if (locs == null || locs.Count == 0) return false;

            Vector2 size = bar.Size;
            // If the RimWorld Replica UI mod has moved or resized the colonist bar, follow it.
            Vector2 bottomLeft = HudMove(new Vector2(locs.Min(v => v.x), locs.Max(v => v.y) + size.y + LabelSpace * Mathf.Max(0.6f, bar.Scale)));
            Vector2 bottomRight = HudMove(new Vector2(locs.Max(v => v.x) + size.x, bottomLeft.y));
            float top = bottomLeft.y + s.belowBarOffset;
            float left = bottomLeft.x;
            float right = bottomRight.x;
            float centre = (left + right) / 2f;
            float maxRow = Mathf.Max(400f, UI.screenWidth - 400f);

            var result = new List<Rect>();
            rects = result;
            var row = new List<Item>();
            float rowWidth = 0f;
            float y = top;
            void Flush()
            {
                float x = centre - rowWidth / 2f;
                foreach (Item it in row)
                {
                    result.Add(new Rect(x, y, it.width, RowHeight));
                    x += it.width + Gap;
                }
                row.Clear();
                rowWidth = 0f;
                y += RowHeight + Gap;
            }
            foreach (Item it in items)
            {
                float add = (row.Count > 0 ? Gap : 0f) + it.width;
                if (row.Count > 0 && rowWidth + add > maxRow) Flush();
                rowWidth += row.Count > 0 ? Gap + it.width : it.width;
                row.Add(it);
            }
            if (row.Count > 0) Flush();
            return true;
        }

        private static System.Func<string, Vector2, Vector2> hudTransform;
        private static bool hudLooked;

        private static Vector2 HudMove(Vector2 p)
        {
            if (!hudLooked)
            {
                hudLooked = true;
                System.Reflection.MethodInfo m = GenTypes.GetTypeInAnyAssembly("RimWorldReplicaHudEditor.Hud")?.GetMethod("TransformPoint");
                if (m != null) hudTransform = (System.Func<string, Vector2, Vector2>)System.Delegate.CreateDelegate(typeof(System.Func<string, Vector2, Vector2>), m);
            }
            return hudTransform == null ? p : hudTransform("colonistBar", p);
        }

        private static List<Rect> Column(List<Item> items, DefensivePositionsSettings s)
        {
            float width = items.Max(i => i.width);
            var rects = new List<Rect>();
            float y = s.panelY;
            foreach (Item it in items)
            {
                rects.Add(new Rect(s.panelX, y, width, RowHeight));
                y += RowHeight + Gap;
            }
            return rects;
        }

        private static void DrawItem(DefensivePositionsComponent comp, Item it, Rect r)
        {
            bool over = Mouse.IsOver(r);
            bool save = it.set == null;
            Color bg = save
                ? (over ? new Color(0.25f, 0.3f, 0.2f, 0.9f) : new Color(0.12f, 0.16f, 0.1f, 0.75f))
                : (over ? new Color(0.25f, 0.25f, 0.25f, 0.85f) : new Color(0.1f, 0.1f, 0.1f, 0.7f));
            Widgets.DrawBoxSolid(r, bg);
            GUI.DrawTexture(new Rect(r.x + 4f, r.y + (r.height - 20f) / 2f, 20f, 20f), it.icon);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x + 28f, r.y, r.width - 32f, r.height), it.label.Truncate(r.width - 32f));
            Text.Anchor = TextAnchor.UpperLeft;
            if (over)
            {
                TooltipHandler.TipRegion(r, it.tip);
                if (!save) comp.ShowPreview(it.set);
            }

            if (save)
            {
                if (Widgets.ButtonInvisible(r)) PositionsMenu.OpenSaveMenu(comp.map);
                return;
            }
            if (over && Event.current.type == EventType.MouseDown && Event.current.button == 1)
            {
                Event.current.Use();
                OpenSetMenu(comp, it.set);
            }
            else if (Widgets.ButtonInvisible(r))
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                comp.Man(it.set);
            }
        }

        private static void OpenSetMenu(DefensivePositionsComponent comp, PositionSet set)
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("Man \"" + set.name + "\"", () => comp.Man(set)),
                new FloatMenuOption("Release \"" + set.name + "\" (undraft)", () => comp.Release(set)),
            };
            List<Pawn> selected = PositionsMenu.SelectedPositionPawns();
            if (selected.Count > 0)
            {
                options.Add(new FloatMenuOption("Update with the " + selected.Count + " selected (add or move them)", () =>
                {
                    set.Set(selected);
                    Messages.Message("Updated \"" + set.name + "\": " + set.Summary + ".", MessageTypeDefOf.TaskCompletion, false);
                }));
            }
            options.Add(new FloatMenuOption("Manage position sets...", () => Find.WindowStack.Add(new Dialog_PositionSets(comp.map))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
