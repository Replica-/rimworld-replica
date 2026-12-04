using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplicaDefensivePositions
{
    // Always-visible buttons in the top-left corner of the map view:
    // one per position set (click = draft everyone in it and send them to their spots),
    // plus "Save positions" while pawns are selected.
    public static class QuickPanel
    {
        private const float Width = 170f;
        private const float RowHeight = 28f;
        private const float Gap = 3f;

        public static void Draw(DefensivePositionsComponent comp)
        {
            DefensivePositionsSettings s = RimWorldReplicaDefensivePositionsMod.Settings;
            List<Pawn> selected = PositionsMenu.SelectedPositionPawns();
            if (comp.sets.Count == 0 && selected.Count == 0) return;

            float x = s.panelX, y = s.panelY;
            Text.Font = GameFont.Small;
            for (int i = 0; i < comp.sets.Count; i++)
            {
                PositionSet set = comp.sets[i];
                Rect r = new Rect(x, y, Width, RowHeight);
                bool over = Mouse.IsOver(r);
                Widgets.DrawBoxSolid(r, over ? new Color(0.25f, 0.25f, 0.25f, 0.85f) : new Color(0.1f, 0.1f, 0.1f, 0.7f));
                GUI.DrawTexture(new Rect(r.x + 4f, r.y + 3f, 22f, 22f), DPTextures.Man);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(r.x + 30f, r.y, r.width - 34f, r.height), set.name.Truncate(r.width - 34f));
                Text.Anchor = TextAnchor.UpperLeft;
                if (over)
                {
                    comp.ShowPreview(set);
                    TooltipHandler.TipRegion(r, "Man \"" + set.name + "\" (" + set.Summary + "): draft them and send them to their positions." + (i < 5 ? "\nHotkey: Options > Keyboard, \"man position set " + (i + 1) + "\"." : "") + "\n\nRight-click: release, update or manage.");
                }
                if (over && Event.current.type == EventType.MouseDown && Event.current.button == 1)
                {
                    Event.current.Use();
                    OpenSetMenu(comp, set);
                }
                else if (Widgets.ButtonInvisible(r))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    comp.Man(set);
                }
                y += RowHeight + Gap;
            }

            if (selected.Count > 0)
            {
                Rect r = new Rect(x, y, Width, RowHeight);
                bool over = Mouse.IsOver(r);
                Widgets.DrawBoxSolid(r, over ? new Color(0.25f, 0.3f, 0.2f, 0.9f) : new Color(0.12f, 0.16f, 0.1f, 0.75f));
                GUI.DrawTexture(new Rect(r.x + 4f, r.y + 3f, 22f, 22f), DPTextures.Save);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(r.x + 30f, r.y, r.width - 34f, r.height), "Save positions (" + selected.Count + ")");
                Text.Anchor = TextAnchor.UpperLeft;
                if (over) TooltipHandler.TipRegion(r, "Save where the selected pawns are standing as a new position set, or update an existing one.");
                if (Widgets.ButtonInvisible(r)) PositionsMenu.OpenSaveMenu(comp.map);
                y += RowHeight + Gap;
            }

            // Keep clicks on the panel from reaching the map underneath.
            GenUI.AbsorbClicksInRect(new Rect(x, s.panelY, Width, y - s.panelY));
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
