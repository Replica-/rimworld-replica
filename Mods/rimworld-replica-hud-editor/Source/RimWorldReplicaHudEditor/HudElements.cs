using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    public enum Pivot { TopLeft, TopCenter, TopRight, BottomLeft, BottomRight }

    // One movable part of the HUD. Bounds are where vanilla draws it, before any move.
    public class HudElement
    {
        public string key;
        public string label;
        public Pivot pivot;
        public bool scalable = true;
        public bool atTop;           // pushed down while main tab buttons sit along the top
        public Func<Rect?> bounds;   // null result = not on screen now
        public string parent;        // moves along with this element as well as on its own
        public bool handleStrip;     // grab it by a strip above it (its children cover the rest)

        public Vector2 PivotPoint(Rect r)
        {
            switch (pivot)
            {
                case Pivot.TopLeft: return new Vector2(r.x, r.y);
                case Pivot.TopCenter: return new Vector2(r.center.x, r.y);
                case Pivot.TopRight: return new Vector2(r.xMax, r.y);
                case Pivot.BottomLeft: return new Vector2(r.x, r.yMax);
                default: return new Vector2(r.xMax, r.yMax);
            }
        }
    }

    public static class Hud
    {
        public const string ColonistBar = "colonistBar";
        public const string Resources = "resources";
        public const string Alerts = "alerts";
        public const string Controls = "controls";
        public const string Letters = "letters";
        public const string Messages = "messages";
        public const string Mouseover = "mouseover";
        public const string PawnHud = "pawnHud";
        public const string BodyHealth = "bodyHealth";
        public const string SkyDialKey = "skyDial";
        public const string Toggles = "toggles";
        public const string TimeSpeed = "timeSpeed";
        public const string Date = "date";
        public const string Weather = "weather";
        public const string Temperature = "temperature";
        public const string Conditions = "conditions";

        public static float lettersBaseY = -1f;

        private static readonly AccessTools.FieldRef<ResourceReadout, float> ResourceHeight =
            AccessTools.FieldRefAccess<ResourceReadout, float>("lastDrawnHeight");
        private static readonly AccessTools.FieldRef<MapInterface, ResourceReadout> ReadoutOf =
            AccessTools.FieldRefAccess<MapInterface, ResourceReadout>("resourceReadout");

        public static readonly List<HudElement> Elements = new List<HudElement>
        {
            new HudElement { key = ColonistBar, label = "Colonist bar", pivot = Pivot.TopCenter, atTop = true, bounds = ColonistBarBounds },
            new HudElement { key = Resources, label = "Resources", pivot = Pivot.TopLeft, atTop = true, bounds = ResourceBounds },
            new HudElement { key = Messages, label = "Messages", pivot = Pivot.TopLeft, atTop = true,
                bounds = () => new Rect(Verse.Messages.MessagesTopLeftStandard.x, Verse.Messages.MessagesTopLeftStandard.y, 480f, 110f) },
            new HudElement { key = Alerts, label = "Alerts", pivot = Pivot.BottomRight, bounds = AlertBounds },
            new HudElement { key = Letters, label = "Letters", pivot = Pivot.BottomRight, bounds = LetterBounds },
            new HudElement { key = Controls, label = "Time, date, weather (all)", pivot = Pivot.BottomRight, bounds = ControlBounds, handleStrip = true },
            new HudElement { key = Toggles, label = "Overlay toggles", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(Toggles) },
            new HudElement { key = TimeSpeed, label = "Time speed", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(TimeSpeed) },
            new HudElement { key = Date, label = "Date", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(Date) },
            new HudElement { key = Weather, label = "Weather", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(Weather) },
            new HudElement { key = Temperature, label = "Temperature", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(Temperature) },
            new HudElement { key = Conditions, label = "Game conditions", pivot = Pivot.BottomRight, parent = Controls, bounds = () => ReadoutsPatch.BoundsOf(Conditions) },
            new HudElement { key = Mouseover, label = "Mouse-over readout", pivot = Pivot.BottomLeft,
                bounds = () => new Rect(10f, UI.screenHeight - 65f - 115f, 280f, 115f) },
            new HudElement { key = SkyDialKey, label = "Sky dial", pivot = Pivot.BottomRight,
                bounds = () => RimWorldReplicaHudEditorMod.Settings.skyDial ? SkyDial.HomeRect : (Rect?)null },
            new HudElement { key = PawnHud, label = "Pawn HUD", pivot = Pivot.BottomLeft, scalable = false, bounds = () => PawnHudPanel.LastRect },
            new HudElement { key = BodyHealth, label = "Body health", pivot = Pivot.TopLeft, scalable = false, bounds = () => BodyHealthPanel.LastRect },
        };

        public static HudElement Get(string key) => Elements.Find(e => e.key == key);

        private static Rect? ColonistBarBounds()
        {
            ColonistBar bar = Find.ColonistBar;
            if (bar == null || !Find.PlaySettings.showColonistBar) return null;
            List<Vector2> locs = bar.DrawLocs;
            if (locs == null || locs.Count == 0) return null;
            Vector2 size = bar.Size;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector2 v in locs)
            {
                x0 = Mathf.Min(x0, v.x); y0 = Mathf.Min(y0, v.y);
                x1 = Mathf.Max(x1, v.x + size.x); y1 = Mathf.Max(y1, v.y + size.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1 + 18f * bar.Scale);
        }

        private static Rect? ResourceBounds()
        {
            ResourceReadout readout = Find.MapUI == null ? null : ReadoutOf(Find.MapUI);
            if (readout == null) return null;
            float max = UI.screenHeight - 207f;
            float h = Mathf.Clamp(ResourceHeight(readout), 40f, max);
            return Prefs.ResourceReadoutCategorized ? new Rect(2f, 7f, 124f, h) : new Rect(7f, 7f, 110f, h);
        }

        private static Rect? AlertBounds()
        {
            float h = Find.Alerts.AlertsHeight;
            if (h <= 0f) h = 28f;
            return new Rect(UI.screenWidth - 154f, Find.LetterStack.LastTopY - h, 154f, h);
        }

        private static Rect? LetterBounds()
        {
            float baseY = lettersBaseY > 0f ? lettersBaseY : UI.screenHeight - 250f;
            float top = Mathf.Min(Find.LetterStack.LastTopY, baseY - 30f);
            return new Rect(UI.screenWidth - 50f, top, 50f, baseY - top);
        }

        private static Rect? ControlBounds()
        {
            float top = lettersBaseY > 0f ? lettersBaseY + 10f : UI.screenHeight - 240f;
            return new Rect(UI.screenWidth - 200f, top, 200f, UI.screenHeight - 35f - top);
        }

        // ---- Moving and scaling ----

        public static float TopShift(HudElement e) =>
            e.atTop && TabBar.TopBarInUse && RimWorldReplicaHudEditorMod.Settings.shiftForTopBar ? TabBar.BarHeight : 0f;

        public static Matrix4x4 UiMatrix => Mathf.Approximately(Prefs.UIScale, 1f)
            ? Matrix4x4.identity
            : Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Prefs.UIScale, Prefs.UIScale, 1f));

        // The element's transform in UI coordinates (identity when untouched).
        public static Matrix4x4 Transform(HudElement e, Rect? boundsNow = null)
        {
            Matrix4x4 parentM = e.parent != null ? Transform(Get(e.parent)) : Matrix4x4.identity;
            ElementLayout l = RimWorldReplicaHudEditorMod.Settings.Layout(e.key);
            Vector2 off = l.offset + new Vector2(0f, TopShift(e));
            float s = e.scalable ? l.scale : 1f;
            if (Mathf.Approximately(s, 1f))
            {
                return parentM * Matrix4x4.Translate(new Vector3(off.x, off.y, 0f));
            }
            Rect? b = boundsNow ?? e.bounds();
            Vector2 p = b.HasValue ? e.PivotPoint(b.Value) : Vector2.zero;
            return parentM * Matrix4x4.Translate(new Vector3(off.x + p.x, off.y + p.y, 0f))
                * Matrix4x4.Scale(new Vector3(s, s, 1f))
                * Matrix4x4.Translate(new Vector3(-p.x, -p.y, 0f));
        }

        public static Rect ScreenRect(HudElement e, Rect r)
        {
            Matrix4x4 m = Transform(e, r);
            Vector3 a = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin, 0f));
            Vector3 b = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax, 0f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public static bool Hidden(string key) => RimWorldReplicaHudEditorMod.Settings.Layout(key).hidden;

        // Prefix helper: false = skip drawing. state = matrix to restore, or null.
        public static bool Begin(string key, out Matrix4x4? state)
        {
            state = null;
            HudElement e = Get(key);
            ElementLayout l = RimWorldReplicaHudEditorMod.Settings.Layout(key);
            if (l.hidden) return false;
            if (l.IsDefault && TopShift(e) == 0f) return true;
            state = GUI.matrix;
            GUI.matrix = UiMatrix * Transform(e);
            return true;
        }

        public static void End(Matrix4x4? state)
        {
            if (state.HasValue) GUI.matrix = state.Value;
        }

        // For other mods (e.g. Defensive Positions): where a point of an element ends up on screen.
        public static Vector2 TransformPoint(string key, Vector2 p)
        {
            HudElement e = Get(key);
            if (e == null) return p;
            Vector3 v = Transform(e).MultiplyPoint3x4(new Vector3(p.x, p.y, 0f));
            return new Vector2(v.x, v.y);
        }
    }

    [HarmonyPatch(typeof(ColonistBar), nameof(ColonistBar.ColonistBarOnGUI))]
    public static class ColonistBarMove
    {
        public static bool Prefix(out Matrix4x4? __state) => Hud.Begin(Hud.ColonistBar, out __state);
        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    [HarmonyPatch(typeof(ResourceReadout), nameof(ResourceReadout.ResourceReadoutOnGUI))]
    public static class ResourcesMove
    {
        public static bool Prefix(out Matrix4x4? __state) => Hud.Begin(Hud.Resources, out __state);
        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    [HarmonyPatch(typeof(AlertsReadout), nameof(AlertsReadout.AlertsReadoutOnGUI))]
    public static class AlertsMove
    {
        public static bool Prefix(out Matrix4x4? __state) => Hud.Begin(Hud.Alerts, out __state);
        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    [HarmonyPatch(typeof(GlobalControls), nameof(GlobalControls.GlobalControlsOnGUI))]
    [HarmonyPriority(Priority.First)]
    public static class ControlsMove
    {
        public static bool Prefix(out Matrix4x4? __state)
        {
            if (Hud.Hidden(Hud.Controls))
            {
                // Hiding the controls keeps the letters, which are drawn from inside them.
                __state = null;
                if (Event.current.type != EventType.Layout) Find.LetterStack.LettersOnGUI(UI.screenHeight - 45f);
                return false;
            }
            return Hud.Begin(Hud.Controls, out __state);
        }

        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    // Letters are drawn from inside the bottom-right controls; they get their own transform, not the controls'.
    [HarmonyPatch(typeof(LetterStack), nameof(LetterStack.LettersOnGUI))]
    public static class LettersMove
    {
        public static bool Prefix(float baseY, out Matrix4x4? __state)
        {
            Hud.lettersBaseY = baseY;
            __state = null;
            if (Hud.Hidden(Hud.Letters)) return false;
            __state = GUI.matrix;
            GUI.matrix = Hud.UiMatrix * Hud.Transform(Hud.Get(Hud.Letters));
            return true;
        }

        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    [HarmonyPatch(typeof(Messages), nameof(Messages.MessagesDoGUI))]
    public static class MessagesMove
    {
        public static bool Prefix(out Matrix4x4? __state)
        {
            __state = null;
            if (Current.ProgramState != ProgramState.Playing) return true;
            return Hud.Begin(Hud.Messages, out __state);
        }

        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }

    [HarmonyPatch(typeof(MouseoverReadout), nameof(MouseoverReadout.MouseoverReadoutOnGUI))]
    public static class MouseoverMove
    {
        public static bool Prefix(out Matrix4x4? __state) => Hud.Begin(Hud.Mouseover, out __state);
        public static void Postfix(Matrix4x4? __state) => Hud.End(__state);
    }
}
