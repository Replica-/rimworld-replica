using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaDefensivePositions
{
    public static class PositionsMenu
    {
        public static List<Pawn> SelectedPositionPawns() =>
            Find.Selector.SelectedPawns.Where(DefensivePositionsComponent.CanTakePosition).ToList();

        // "Save positions": new set, or update / replace an existing one with the selected pawns' spots.
        public static void OpenSaveMenu(Map map)
        {
            DefensivePositionsComponent comp = DefensivePositionsComponent.For(map);
            List<Pawn> pawns = SelectedPositionPawns();
            if (comp == null || pawns.Count == 0) return;
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("New position set...", () =>
                    Find.WindowStack.Add(new Dialog_NamePositionSet(comp.NextName(), name =>
                    {
                        var set = new PositionSet { name = name };
                        set.Set(pawns);
                        comp.sets.Add(set);
                        Messages.Message("Saved \"" + set.name + "\": " + set.Summary + ".", MessageTypeDefOf.TaskCompletion, false);
                    }))),
            };
            foreach (PositionSet s in comp.sets)
            {
                PositionSet set = s;
                options.Add(new FloatMenuOption("Update \"" + set.name + "\" (add or move the selected pawns)", () =>
                {
                    set.Set(pawns);
                    Messages.Message("Updated \"" + set.name + "\": " + set.Summary + ".", MessageTypeDefOf.TaskCompletion, false);
                }));
                options.Add(new FloatMenuOption("Replace \"" + set.name + "\" with only the selected pawns", () =>
                {
                    set.entries.Clear();
                    set.Set(pawns);
                    Messages.Message("Replaced \"" + set.name + "\": " + set.Summary + ".", MessageTypeDefOf.TaskCompletion, false);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        // The toolbar button: man or release any set, without selecting anyone.
        public static void OpenSetsMenu(Map map)
        {
            DefensivePositionsComponent comp = DefensivePositionsComponent.For(map);
            if (comp == null) return;
            var options = new List<FloatMenuOption>();
            foreach (PositionSet s in comp.sets)
            {
                PositionSet set = s;
                options.Add(new FloatMenuOption("Man \"" + set.name + "\" (" + set.Summary + ")", () => comp.Man(set), mouseoverGuiAction: _ => comp.DrawPreview(set)));
            }
            foreach (PositionSet s in comp.sets)
            {
                PositionSet set = s;
                options.Add(new FloatMenuOption("Release \"" + set.name + "\" (undraft)", () => comp.Release(set)));
            }
            if (comp.sets.Count == 0)
            {
                options.Add(new FloatMenuOption("No position sets yet: select pawns, place them, then press Save positions", null));
            }
            options.Add(new FloatMenuOption("Manage position sets...", () => Find.WindowStack.Add(new Dialog_PositionSets(map))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    // A button that acts once for the whole selection, not once per selected pawn.
    // (Command_Action's own onHover draws the set's spots while hovering.)
    public class Command_Once : Command_Action
    {
        public System.Func<IEnumerable<FloatMenuOption>> rightClick;

        public override bool InheritInteractionsFrom(Gizmo other) => false;

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (FloatMenuOption o in base.RightClickFloatMenuOptions) yield return o;
                if (rightClick == null) yield break;
                foreach (FloatMenuOption o in rightClick()) yield return o;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class PawnGizmosPatch
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;
            if (!RimWorldReplicaDefensivePositionsMod.Settings.showPawnButtons) yield break;
            if (!DefensivePositionsComponent.CanTakePosition(__instance)) yield break;
            Map map = __instance.Map;
            DefensivePositionsComponent comp = DefensivePositionsComponent.For(map);
            if (comp == null) yield break;

            yield return new Command_Once
            {
                defaultLabel = "Save positions",
                defaultDesc = "Save where the selected pawns are standing as a position set, or update an existing set. Man a set later to draft everyone in it and send them back to these spots.",
                icon = DPTextures.Save,
                action = () => PositionsMenu.OpenSaveMenu(map),
            };

            int shown = 0;
            foreach (PositionSet s in comp.sets)
            {
                if (shown++ >= RimWorldReplicaDefensivePositionsMod.Settings.maxSetButtons) break;
                PositionSet set = s;
                yield return new Command_Once
                {
                    defaultLabel = "Man: " + set.name,
                    defaultDesc = "Draft everyone in \"" + set.name + "\" (" + set.Summary + ") and send them to their saved positions. Hover to see the spots.\n\nRight-click to release (undraft) the set or manage sets.",
                    icon = DPTextures.Man,
                    action = () => comp.Man(set),
                    onHover = () => comp.DrawPreview(set),
                    groupKey = 7310 + set.GetHashCode() % 1000,
                    rightClick = () => new[]
                    {
                        new FloatMenuOption("Release \"" + set.name + "\" (undraft)", () => comp.Release(set)),
                        new FloatMenuOption("Manage position sets...", () => Find.WindowStack.Add(new Dialog_PositionSets(map))),
                    },
                };
            }
        }
    }

    // A castle button in the bottom-right toolbar (next to the zone and room toggles).
    [HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
    public static class ToolbarButton
    {
        public static void Postfix(WidgetRow row, bool worldView)
        {
            if (worldView || row == null || Find.CurrentMap == null || !RimWorldReplicaDefensivePositionsMod.Settings.showToolbarButton) return;
            if (row.ButtonIcon(DPTextures.Sets, "Defensive positions: man or release a position set, or manage them."))
            {
                PositionsMenu.OpenSetsMenu(Find.CurrentMap);
            }
        }
    }

    public class Dialog_NamePositionSet : Window
    {
        private string name;
        private readonly System.Action<string> onDone;
        private bool focused;

        public override Vector2 InitialSize => new Vector2(400f, 170f);

        public Dialog_NamePositionSet(string name, System.Action<string> onDone)
        {
            this.name = name;
            this.onDone = onDone;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnAccept = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Name this position set");
            Text.Font = GameFont.Small;
            GUI.SetNextControlName("PositionSetName");
            name = Widgets.TextField(new Rect(inRect.x, inRect.y + 44f, inRect.width, 30f), name);
            if (!focused)
            {
                UI.FocusControl("PositionSetName", this);
                focused = true;
            }
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (Widgets.ButtonText(new Rect(inRect.xMax - 120f, inRect.yMax - 36f, 120f, 36f), "Save") || enter)
            {
                if (enter) Event.current.Use();
                onDone(name.NullOrEmpty() ? "Positions" : name.Trim());
                Close();
            }
        }
    }

    public class Dialog_PositionSets : Window
    {
        private readonly Map map;
        private Vector2 scroll;
        private PositionSet expanded;

        public override Vector2 InitialSize => new Vector2(700f, 560f);

        public Dialog_PositionSets(Map map)
        {
            this.map = map;
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            preventCameraMotion = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Position sets");
            Text.Font = GameFont.Small;
            DefensivePositionsComponent comp = DefensivePositionsComponent.For(map);
            if (comp == null) return;
            List<PositionSet> sets = comp.sets;
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 22f), "The first five can be given hotkeys in Options > Keyboard (\"man position set 1-5\").");
            GUI.color = Color.white;

            float rowH = 36f;
            float height = sets.Sum(s => rowH + (s == expanded ? s.entries.Count * 28f + 4f : 0f));
            Rect outRect = new Rect(inRect.x, inRect.y + 60f, inRect.width, inRect.height - 60f - 50f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y = 0f;
            PositionSet remove = null;
            int moveUp = -1;
            for (int i = 0; i < sets.Count; i++)
            {
                PositionSet set = sets[i];
                Rect row = new Rect(0f, y, view.width, rowH);
                Widgets.DrawHighlightIfMouseover(row);
                if (Mouse.IsOver(row)) comp.DrawPreview(set);
                if (i > 0 && Widgets.ButtonImage(new Rect(row.x, row.y + 10f, 16f, 16f), TexButton.ReorderUp, true, "Move up")) moveUp = i;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(row.x + 20f, row.y, 24f, rowH), (i + 1).ToString());
                Text.Anchor = TextAnchor.UpperLeft;
                set.name = Widgets.TextField(new Rect(row.x + 44f, row.y + 4f, 190f, 28f), set.name);
                if (Widgets.ButtonText(new Rect(row.x + 240f, row.y + 4f, 90f, 28f), set.Summary + (set == expanded ? " ▲" : " ▼")))
                {
                    expanded = set == expanded ? null : set;
                }
                if (Widgets.ButtonText(new Rect(row.xMax - 230f, row.y + 4f, 70f, 28f), "Man")) comp.Man(set);
                if (Widgets.ButtonText(new Rect(row.xMax - 155f, row.y + 4f, 80f, 28f), "Release")) comp.Release(set);
                if (Widgets.ButtonImage(new Rect(row.xMax - 26f, row.y + 8f, 20f, 20f), TexButton.Delete, true, "Delete this set")) remove = set;
                y += rowH;

                if (set == expanded)
                {
                    PositionEntry drop = null;
                    foreach (PositionEntry e in set.entries)
                    {
                        Rect r = new Rect(row.x + 44f, y, view.width - 60f, 26f);
                        if (e.pawn != null) Widgets.ThingIcon(new Rect(r.x, r.y + 1f, 24f, 24f), e.pawn);
                        Text.Anchor = TextAnchor.MiddleLeft;
                        Widgets.Label(new Rect(r.x + 30f, r.y, 200f, 26f), e.pawn?.LabelShortCap ?? "(gone)");
                        GUI.color = ColoredText.SubtleGrayColor;
                        Widgets.Label(new Rect(r.x + 230f, r.y, 120f, 26f), "at " + e.cell.x + ", " + e.cell.z);
                        GUI.color = Color.white;
                        Text.Anchor = TextAnchor.UpperLeft;
                        if (Widgets.ButtonText(new Rect(r.xMax - 140f, r.y + 1f, 110f, 24f), "Take them off")) drop = e;
                        y += 28f;
                    }
                    if (drop != null) set.entries.Remove(drop);
                    y += 4f;
                }
            }
            Widgets.EndScrollView();
            if (moveUp > 0)
            {
                PositionSet m = sets[moveUp];
                sets.RemoveAt(moveUp);
                sets.Insert(moveUp - 1, m);
            }
            if (remove != null)
            {
                PositionSet r = remove;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Delete the position set \"" + r.name + "\"?", () => sets.Remove(r), destructive: true));
            }
            if (sets.Count == 0)
            {
                Widgets.Label(new Rect(inRect.x, inRect.y + 64f, inRect.width, 60f), "No position sets yet. Select your pawns, move them where they should stand, then press Save positions.");
            }
        }
    }
}
