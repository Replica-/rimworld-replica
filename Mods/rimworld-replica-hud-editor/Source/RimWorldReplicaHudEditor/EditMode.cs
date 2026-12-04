using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplicaHudEditor
{
    // HUD edit mode: a handle over each element. Drag to move, scroll to resize,
    // right-click to reset or hide. Input is handled before the HUD draws so the
    // elements underneath don't also react; the handles are drawn on top of everything.
    public static class EditMode
    {
        public static bool Active;

        private static string dragKey;
        private static Vector2 dragStartMouse, dragStartOffset;
        private const float Snap = 8f;

        private static readonly Color Outline = new Color(0.35f, 0.8f, 1f, 0.9f);
        private static readonly Color OutlineHidden = new Color(1f, 0.45f, 0.35f, 0.8f);
        private static readonly Color Fill = new Color(0.35f, 0.8f, 1f, 0.12f);

        public static void Toggle()
        {
            Active = !Active;
            dragKey = null;
            (Active ? SoundDefOf.Tick_High : SoundDefOf.Tick_Low).PlayOneShotOnCamera();
            if (!Active) RimWorldReplicaHudEditorMod.Save();
        }

        private static IEnumerable<(HudElement e, Rect screen, Rect local)> Handles()
        {
            foreach (HudElement e in Hud.Elements)
            {
                Rect? b = e.bounds();
                if (!b.HasValue) continue;
                Rect screen = Hud.ScreenRect(e, b.Value);
                if (e.handleStrip) screen = new Rect(screen.x, screen.y - 20f, screen.width, 18f);
                if (screen.width < 24f) screen.xMin = screen.xMax - 24f;
                if (screen.height < 20f) screen.height = 20f;
                yield return (e, screen, b.Value);
            }
        }

        private static Rect ToolbarRect => new Rect(UI.screenWidth / 2f - 260f, UI.screenHeight / 2f - 60f, 520f, 92f);

        // Called before the HUD draws.
        public static void HandleInput()
        {
            if (!Active) return;
            Event ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            {
                Toggle();
                ev.Use();
                return;
            }
            Vector2 mouse = ev.mousePosition;
            if (ToolbarRect.Contains(mouse)) return;
            if (dragKey == null)
            {
                // Menus and dialogs over a handle get the click, not the handle.
                Window w = Find.WindowStack.GetWindowAt(mouse);
                if (w != null && !(w is ImmediateWindow) && !(w is MainTabWindow)) return;
            }

            if (dragKey != null)
            {
                if (ev.type == EventType.MouseDrag || ev.type == EventType.MouseMove)
                {
                    ElementLayout l = RimWorldReplicaHudEditorMod.Settings.Layout(dragKey);
                    Vector2 off = dragStartOffset + (mouse - dragStartMouse);
                    if (!ev.shift) off = new Vector2(Mathf.Round(off.x / Snap) * Snap, Mathf.Round(off.y / Snap) * Snap);
                    l.offset = off;
                    ev.Use();
                }
                else if (ev.rawType == EventType.MouseUp)
                {
                    dragKey = null;
                    RimWorldReplicaHudEditorMod.Save();
                    ev.Use();
                }
                return;
            }

            // Topmost (last listed) handle wins.
            HudElement hit = null;
            foreach (var h in Handles())
            {
                if (h.screen.Contains(mouse)) hit = h.e;
            }
            if (hit == null) return;
            ElementLayout layout = RimWorldReplicaHudEditorMod.Settings.Layout(hit.key);

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                dragKey = hit.key;
                dragStartMouse = mouse;
                dragStartOffset = layout.offset;
                ev.Use();
            }
            else if (ev.type == EventType.MouseDown && ev.button == 1)
            {
                OpenMenu(hit, layout);
                ev.Use();
            }
            else if (ev.type == EventType.ScrollWheel && hit.scalable)
            {
                layout.scale = Mathf.Clamp(Mathf.Round((layout.scale - ev.delta.y * 0.02f) * 20f) / 20f, 0.5f, 2f);
                ev.Use();
            }
            else if (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp)
            {
                ev.Use();
            }
        }

        private static void OpenMenu(HudElement e, ElementLayout l)
        {
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption(l.hidden ? "Show " + e.label : "Hide " + e.label, () => { l.hidden = !l.hidden; RimWorldReplicaHudEditorMod.Save(); }),
                new FloatMenuOption("Reset position", () => { l.offset = Vector2.zero; RimWorldReplicaHudEditorMod.Save(); }),
            };
            if (e.scalable)
            {
                options.Add(new FloatMenuOption("Reset size (now " + l.scale.ToStringPercent() + ")", () => { l.scale = 1f; RimWorldReplicaHudEditorMod.Save(); }));
                foreach (float s in new[] { 0.75f, 0.9f, 1.1f, 1.25f, 1.5f })
                {
                    float size = s;
                    options.Add(new FloatMenuOption("Size " + size.ToStringPercent(), () => { l.scale = size; RimWorldReplicaHudEditorMod.Save(); }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options, e.label));
        }

        // Called after everything else has drawn.
        public static void Draw()
        {
            if (!Active || Event.current.type != EventType.Repaint && Event.current.type != EventType.MouseDown
                && Event.current.type != EventType.MouseUp && Event.current.type != EventType.KeyDown) return;

            if (Event.current.type == EventType.Repaint)
            {
                Text.Font = GameFont.Tiny;
                foreach (var h in Handles())
                {
                    ElementLayout l = RimWorldReplicaHudEditorMod.Settings.Layout(h.e.key);
                    bool over = Mouse.IsOver(h.screen) || dragKey == h.e.key;
                    Widgets.DrawBoxSolid(h.screen, over ? new Color(Fill.r, Fill.g, Fill.b, 0.25f) : Fill);
                    GUI.color = l.hidden ? OutlineHidden : Outline;
                    Widgets.DrawBox(h.screen, over ? 2 : 1);
                    string label = h.e.label + (l.hidden ? " (hidden)" : "")
                        + (h.e.scalable && !Mathf.Approximately(l.scale, 1f) ? " " + l.scale.ToStringPercent() : "");
                    Vector2 size = Text.CalcSize(label);
                    Rect tag = new Rect(h.screen.x, h.screen.y, Mathf.Min(size.x + 8f, Mathf.Max(h.screen.width, 60f)), 18f);
                    if (tag.xMax > UI.screenWidth) tag.x = UI.screenWidth - tag.width;
                    Widgets.DrawBoxSolid(tag, new Color(0f, 0f, 0f, 0.75f));
                    GUI.color = Color.white;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(tag.x + 4f, tag.y, tag.width - 4f, tag.height), label.Truncate(tag.width - 6f));
                    Text.Anchor = TextAnchor.UpperLeft;
                }
                Text.Font = GameFont.Small;
            }
            DrawToolbar();
        }

        private static void DrawToolbar()
        {
            Rect r = ToolbarRect;
            Find.WindowStack.ImmediateWindow(0x52455049, r, WindowLayer.Super, () =>
            {
                Rect inner = r.AtZero().ContractedBy(8f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperCenter;
                Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), "HUD edit mode");
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.8f, 0.8f, 0.8f);
                Widgets.Label(new Rect(inner.x, inner.y + 22f, inner.width, 20f),
                    "Drag to move (hold Shift for no snapping). Scroll to resize. Right-click to hide or reset.");
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                float bw = (inner.width - 12f) / 4f;
                float y = inner.yMax - 30f;
                if (Widgets.ButtonText(new Rect(inner.x, y, bw, 30f), "Options..."))
                {
                    Find.WindowStack.Add(new Dialog_ModSettings(RimWorldReplicaHudEditorMod.Instance));
                }
                if (Widgets.ButtonText(new Rect(inner.x + (bw + 4f), y, bw, 30f), "Show all"))
                {
                    foreach (ElementLayout l in RimWorldReplicaHudEditorMod.Settings.layouts) l.hidden = false;
                }
                if (Widgets.ButtonText(new Rect(inner.x + (bw + 4f) * 2f, y, bw, 30f), "Reset all"))
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Put every HUD element back where it started, at its normal size, and show the hidden ones?",
                        () => { RimWorldReplicaHudEditorMod.Settings.layouts.Clear(); RimWorldReplicaHudEditorMod.Save(); }, true));
                }
                if (Widgets.ButtonText(new Rect(inner.x + (bw + 4f) * 3f, y, bw, 30f), "Done"))
                {
                    Toggle();
                }
            }, doBackground: true, absorbInputAroundWindow: false, shadowAlpha: 0.5f);
        }
    }

    [HarmonyPatch(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI))]
    public static class EditModeHook
    {
        public static void Prefix()
        {
            if (Current.ProgramState != ProgramState.Playing) return;
            if (UiKeys.ToggleEdit != null && UiKeys.ToggleEdit.KeyDownEvent)
            {
                EditMode.Toggle();
                Event.current.Use();
            }
            EditMode.HandleInput();
        }

        public static void Postfix()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null) return;
            PawnHudPanel.OnGUI();
            BodyHealthPanel.OnGUI();
            EditMode.Draw();
        }
    }

    [DefOf]
    public static class UiKeys
    {
        public static KeyBindingDef Replica_ToggleHudEdit;
        public static KeyBindingDef ToggleEdit => Replica_ToggleHudEdit;

        static UiKeys() => DefOfHelper.EnsureInitializedInCtor(typeof(UiKeys));
    }

    // Buttons in the bottom-right toolbar: HUD edit mode, and the wealth breakdown.
    [HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
    public static class ToolbarButtons
    {
        private static Texture2D editIcon;

        public static void Postfix(WidgetRow row, bool worldView)
        {
            if (worldView || row == null) return;
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            if (s.showEditButton)
            {
                if (editIcon == null) editIcon = ContentFinder<Texture2D>.Get("UI/Buttons/DragHash");
                if (row.ButtonIcon(editIcon, "HUD edit mode: move, resize or hide parts of the screen." + KeyHint()))
                {
                    EditMode.Toggle();
                }
            }
            if (s.wealthButton && ThingDefOf.Silver.uiIcon != null)
            {
                if (row.ButtonIcon(ThingDefOf.Silver.uiIcon, "Colony wealth: what your wealth is made of, and how it counts towards raids."))
                {
                    Find.WindowStack.Add(new Dialog_Wealth(Find.CurrentMap));
                }
            }
        }

        private static string KeyHint()
        {
            KeyBindingDef k = UiKeys.ToggleEdit;
            return k != null && k.MainKey != KeyCode.None ? "\nHotkey: " + k.MainKeyLabel : "\nSet a hotkey in Options > Keyboard.";
        }
    }
}
