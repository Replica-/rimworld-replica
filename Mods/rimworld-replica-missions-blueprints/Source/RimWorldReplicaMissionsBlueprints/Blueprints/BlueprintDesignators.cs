using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // Architect > Orders > Copy blueprint: drag over buildings to save them as a blueprint.
    public class Designator_CopyBlueprint : Designator
    {
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;
        public override bool DragDrawMeasurements => true;

        public Designator_CopyBlueprint()
        {
            defaultLabel = "Copy blueprint";
            defaultDesc = "Drag over your buildings to save them as a blueprint: walls, furniture, workbenches, floors and the bills (work orders) on each workbench. Place it anywhere with Place blueprint.";
            icon = MissionTextures.CopyBlueprint;
            useMouseIcon = true;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            soundSucceeded = SoundDefOf.Designate_PlanAdd;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            return c.InBounds(Map) && !c.Fogged(Map);
        }

        // On-screen toggles (bottom left, above the Architect menu) for what gets copied.
        public override void DoExtraGuiControls(float leftX, float bottomY)
        {
            var s = RimWorldReplicaMissionsBlueprintsMod.Settings;
            Rect win = new Rect(leftX, bottomY - 120f, 200f, 120f);
            Find.WindowStack.ImmediateWindow(73914521, win, WindowLayer.GameUI, () =>
            {
                Rect inner = win.AtZero().ContractedBy(8f);
                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), "Copy:");
                bool b = s.copyBuildings, f = s.copyFloors, w = s.copyBills;
                Widgets.CheckboxLabeled(new Rect(inner.x, inner.y + 26f, inner.width, 24f), "Buildings", ref b);
                Widgets.CheckboxLabeled(new Rect(inner.x, inner.y + 52f, inner.width, 24f), "Floors", ref f);
                if (b)
                {
                    Widgets.CheckboxLabeled(new Rect(inner.x, inner.y + 78f, inner.width, 24f), "Workbench bills", ref w);
                }
                if (b != s.copyBuildings || f != s.copyFloors || w != s.copyBills)
                {
                    s.copyBuildings = b;
                    s.copyFloors = f;
                    s.copyBills = w;
                    s.Write();
                }
            });
        }

        public override void DesignateSingleCell(IntVec3 c) => DesignateMultiCell(new[] { c });

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            var s = RimWorldReplicaMissionsBlueprintsMod.Settings;
            if (!s.copyBuildings && !s.copyFloors)
            {
                Messages.Message("Turn on Buildings or Floors (bottom left) to copy something.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            SavedBlueprint bp = SavedBlueprint.Capture(Map, cells.ToList(), s.copyBuildings, s.copyFloors, s.copyBuildings && s.copyBills);
            if (bp.sketch.Entities.Count == 0)
            {
                string what = s.copyBuildings && s.copyFloors ? "your buildings or built floors" : s.copyBuildings ? "your buildings" : "built floors";
                Messages.Message("Nothing to copy there: drag over " + what + ".", MessageTypeDefOf.RejectInput, false);
                return;
            }
            BlueprintComponent comp = BlueprintComponent.Instance;
            bp.name = comp.NextName();
            Find.WindowStack.Add(new Dialog_NameBlueprint(bp.name, name =>
            {
                bp.name = name;
                comp.blueprints.Add(bp);
                Messages.Message("Saved blueprint \"" + bp.name + "\": " + bp.Summary + ".", MessageTypeDefOf.TaskCompletion, false);
            }));
        }
    }

    // Architect > Orders > Place blueprint: pick a saved blueprint, rotate with Q/E, click to place it.
    public class Designator_PlaceBlueprint : Designator
    {
        private SavedBlueprint chosen;
        private Sketch working;       // rotated copy of the chosen blueprint
        private Rot4 rotation = Rot4.North;

        public Designator_PlaceBlueprint()
        {
            defaultLabel = "Place blueprint";
            defaultDesc = "Place one of your saved blueprints. Q and E rotate it. Colonists build it like any other blueprint, and workbenches get their bills back when they're finished.";
            icon = MissionTextures.PlaceBlueprint;
            useMouseIcon = true;
            soundSucceeded = SoundDefOf.Designate_PlaceBuilding;
        }

        public override void ProcessInput(Event ev)
        {
            if (!CheckCanInteract()) return;
            BlueprintComponent comp = BlueprintComponent.Instance;
            var options = new List<FloatMenuOption>();
            if (comp != null)
            {
                foreach (SavedBlueprint bp in comp.blueprints)
                {
                    SavedBlueprint b = bp;
                    options.Add(new FloatMenuOption(b.name + "  (" + b.Summary + ")", () =>
                    {
                        Choose(b);
                        Find.DesignatorManager.Select(this);
                    }));
                }
            }
            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("No blueprints yet: use Copy blueprint first", null));
            }
            options.Add(new FloatMenuOption("Manage blueprints...", () => Find.WindowStack.Add(new Dialog_Blueprints())));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        public void Choose(SavedBlueprint bp)
        {
            chosen = bp;
            rotation = Rot4.North;
            working = bp.sketch.DeepCopy();
        }

        private void SetRotation(Rot4 rot)
        {
            if (chosen == null) return;
            rotation = rot;
            working = chosen.sketch.DeepCopy();
            working.Rotate(rot);
        }

        public override bool CanRemainSelected() => working != null;

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (working == null) return false;
            if (!c.InBounds(Map)) return false;
            if (working.AnyThingOutOfBounds(Map, c)) return "Part of the blueprint is off the map.";
            return true;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            if (working == null) return;
            Map map = Map;
            int failed = 0;
            working.Spawn(map, c, Faction.OfPlayer, Sketch.SpawnPosType.Unchanged, Sketch.SpawnMode.Blueprint,
                onFailedToSpawnThing: (cell, e) => { if (!e.IsSameSpawned(cell, map)) failed++; });

            BlueprintComponent comp = BlueprintComponent.Instance;
            if (comp != null)
            {
                foreach (SketchThing st in working.Things)
                {
                    if (!(st is SketchThingWithBills wb) || wb.bills.Count == 0) continue;
                    IntVec3 at = st.pos + c;
                    if (st.GetSpawnedBlueprintOrFrame(at, map) != null)
                    {
                        comp.AddPending(map, at, st.def, wb.bills);
                    }
                }
            }
            if (failed > 0)
            {
                Messages.Message("Placed \"" + chosen.name + "\", but " + failed + " part" + (failed == 1 ? "" : "s") + " couldn't be placed (blocked or wrong terrain).", MessageTypeDefOf.CautionInput, false);
            }
        }

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            if (working == null) return;
            IntVec3 mouse = UI.MouseCell();
            if (mouse.InBounds(Map)) working.DrawGhost(mouse, Sketch.SpawnPosType.Unchanged);
        }

        public override void SelectedProcessInput(Event ev)
        {
            base.SelectedProcessInput(ev);
            if (KeyBindingDefOf.Designator_RotateRight.KeyDownEvent)
            {
                SetRotation(rotation.Rotated(RotationDirection.Clockwise));
            }
            if (KeyBindingDefOf.Designator_RotateLeft.KeyDownEvent)
            {
                SetRotation(rotation.Rotated(RotationDirection.Counterclockwise));
            }
        }

        public override void DoExtraGuiControls(float leftX, float bottomY)
        {
            if (working != null)
            {
                DesignatorUtility.GUIDoRotationControls(leftX, bottomY, rotation, SetRotation);
            }
            base.DoExtraGuiControls(leftX, bottomY);
        }

        public override void DrawMouseAttachments()
        {
            base.DrawMouseAttachments();
            if (chosen != null)
            {
                Vector2 at = Event.current.mousePosition + new Vector2(20f, 20f);
                Widgets.Label(new Rect(at.x, at.y, 260f, 24f), chosen.name);
            }
        }
    }

    public class Dialog_NameBlueprint : Window
    {
        private string name;
        private readonly System.Action<string> onDone;
        private bool focused;

        public override Vector2 InitialSize => new Vector2(400f, 170f);

        public Dialog_NameBlueprint(string name, System.Action<string> onDone)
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
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Name this blueprint");
            Text.Font = GameFont.Small;
            GUI.SetNextControlName("BlueprintName");
            name = Widgets.TextField(new Rect(inRect.x, inRect.y + 44f, inRect.width, 30f), name);
            if (!focused)
            {
                UI.FocusControl("BlueprintName", this);
                focused = true;
            }
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (Widgets.ButtonText(new Rect(inRect.xMax - 120f, inRect.yMax - 36f, 120f, 36f), "Save") || enter)
            {
                if (enter) Event.current.Use();
                onDone(name.NullOrEmpty() ? "Blueprint" : name.Trim());
                Close();
            }
        }
    }

    public class Dialog_Blueprints : Window
    {
        private Vector2 scroll;

        public override Vector2 InitialSize => new Vector2(640f, 520f);

        public Dialog_Blueprints()
        {
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Blueprints");
            Text.Font = GameFont.Small;
            BlueprintComponent comp = BlueprintComponent.Instance;
            if (comp == null) return;
            List<SavedBlueprint> list = comp.blueprints;

            Rect outRect = new Rect(inRect.x, inRect.y + 42f, inRect.width, inRect.height - 42f - 50f);
            Rect view = new Rect(0f, 0f, outRect.width - 16f, list.Count * 40f);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y = 0f;
            SavedBlueprint remove = null;
            int moveUp = -1;
            for (int i = 0; i < list.Count; i++)
            {
                SavedBlueprint bp = list[i];
                Rect row = new Rect(0f, y, view.width, 36f);
                Widgets.DrawHighlightIfMouseover(row);
                if (i > 0 && Widgets.ButtonImage(new Rect(row.x, row.y + 10f, 16f, 16f), TexButton.ReorderUp, true, "Move up")) moveUp = i;
                bp.name = Widgets.TextField(new Rect(row.x + 22f, row.y + 4f, 200f, 28f), bp.name);
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(new Rect(row.x + 230f, row.y, row.width - 340f, 36f), bp.Summary);
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                if (Widgets.ButtonText(new Rect(row.xMax - 100f, row.y + 4f, 64f, 28f), "Place"))
                {
                    var d = new Designator_PlaceBlueprint();
                    d.Choose(bp);
                    Find.DesignatorManager.Select(d);
                    Close();
                }
                if (Widgets.ButtonImage(new Rect(row.xMax - 26f, row.y + 8f, 20f, 20f), TexButton.Delete, true, "Delete this blueprint"))
                {
                    remove = bp;
                }
                y += 40f;
            }
            Widgets.EndScrollView();
            if (moveUp > 0)
            {
                SavedBlueprint m = list[moveUp];
                list.RemoveAt(moveUp);
                list.Insert(moveUp - 1, m);
            }
            if (remove != null)
            {
                SavedBlueprint r = remove;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Delete the blueprint \"" + r.name + "\"?", () => list.Remove(r), destructive: true));
            }
            if (list.Count == 0)
            {
                Widgets.Label(new Rect(inRect.x, inRect.y + 50f, inRect.width, 60f), "No blueprints yet. Use Architect > Orders > Copy blueprint and drag over some buildings.");
            }
        }
    }
}
