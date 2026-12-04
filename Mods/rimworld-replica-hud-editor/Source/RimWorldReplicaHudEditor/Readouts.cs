using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // The bottom-right controls, drawn piece by piece so each piece (overlay toggles, time speed,
    // date, weather, temperature, game conditions) can be hidden or moved on its own. A moved piece
    // leaves the stack, and the pieces above it close the gap. The block as a whole moves too.
    [HarmonyPatch(typeof(GlobalControls), nameof(GlobalControls.GlobalControlsOnGUI))]
    public static class ReadoutsPatch
    {
        private static readonly AccessTools.FieldRef<GlobalControls, WidgetRow> RowVisibility =
            AccessTools.FieldRefAccess<GlobalControls, WidgetRow>("rowVisibility");

        private static readonly Func<string> TemperatureString =
            AccessTools.MethodDelegate<Func<string>>(AccessTools.Method(typeof(GlobalControls), "TemperatureString"));

        private static readonly Action<Rect, TimedDetectionRaids> DoCountdownTimer =
            AccessTools.MethodDelegate<Action<Rect, TimedDetectionRaids>>(AccessTools.Method(typeof(GlobalControls), "DoCountdownTimer"));

        // Where each piece sat last frame, before any move (for edit-mode handles).
        private static readonly Dictionary<string, Rect> bounds = new Dictionary<string, Rect>();

        public static string MouseTemperature()
        {
            try { return TemperatureString(); } catch { return null; }
        }

        public static Rect? BoundsOf(string key) => bounds.TryGetValue(key, out Rect r) ? r : (Rect?)null;

        private delegate void Drawer(ref float y);

        private static void Piece(string key, bool on, float x, float width, ref float y, float guessHeight, Drawer draw)
        {
            ElementLayout l = RimWorldReplicaHudEditorMod.Settings.Layout(key);
            if (!on || l.hidden)
            {
                bounds[key] = new Rect(x, y - guessHeight, width, guessHeight);
                return;
            }
            bool detached = !l.IsDefault;
            float yy = y;
            Matrix4x4 saved = GUI.matrix;
            if (detached) GUI.matrix = Hud.UiMatrix * Hud.Transform(Hud.Get(key));
            try
            {
                draw(ref yy);
            }
            finally
            {
                GUI.matrix = saved;
            }
            bounds[key] = new Rect(x, yy, width, Mathf.Max(4f, y - yy));
            if (!detached) y = yy;
        }

        public static bool Prefix(GlobalControls __instance, bool __runOriginal)
        {
            if (!__runOriginal) return false;
            if (Event.current.type == EventType.Layout) return false;
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            Map map = Find.CurrentMap;
            // The sky dial shows weather, temperature and date, so these can step aside.
            bool dial = s.skyDial && s.skyDialHidesReadouts;
            float w = UI.screenWidth;
            float x = w - 200f;
            float y = UI.screenHeight - 35f;
            GenUI.DrawTextWinterShadow(new Rect(w - 270, UI.screenHeight - 450, 270f, 450f));
            y -= 4f;
            Piece(Hud.Toggles, s.showPlaySettings, x, 200f, ref y, 28f, (ref float yy) =>
            {
                GlobalControlsUtility.DoPlaySettings(RowVisibility(__instance), false, ref yy);
                yy -= 4f;
            });
            Piece(Hud.TimeSpeed, s.showTimeControls, x, 200f, ref y, 28f, (ref float yy) =>
            {
                GlobalControlsUtility.DoTimespeedControls(x, 200f, ref yy);
                yy -= 4f;
            });
            Piece(Hud.Date, s.showDate && !dial, x, 200f, ref y, 26f, (ref float yy) => GlobalControlsUtility.DoDate(x, 200f, ref yy));
            if (!map.IsPocketMap)
            {
                Piece(Hud.Weather, s.showWeather && !dial, w - 222f, 222f, ref y, 26f, (ref float yy) =>
                {
                    Rect weather = new Rect(x - 22f, yy - 26f, 230f, 26f);
                    map.weatherManager.DoWeatherGUI(weather);
                    yy -= weather.height;
                });
            }
            Piece(Hud.Temperature, s.showTemperature && !dial, x, 200f, ref y, 26f, (ref float yy) =>
            {
                Rect temp = new Rect(x - 100f, yy - 26f, 293f, 26f);
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(temp, TemperatureString());
                Text.Anchor = TextAnchor.UpperLeft;
                yy -= 26f;
            });
            float condW = 154f;
            float condH = map.gameConditionManager.TotalHeightAt(condW);
            if (condH > 0f || EditMode.Active)
            {
                Piece(Hud.Conditions, s.showConditions, w - condW, condW, ref y, Mathf.Max(condH, 26f), (ref float yy) =>
                {
                    Rect cond = new Rect(w - condW, yy - condH, condW, condH);
                    map.gameConditionManager.DoConditionsUI(cond);
                    yy -= cond.height;
                });
            }
            if (DebugViewSettings.showMemoryInfo) GlobalControlsUtility.DrawMemoryInfo(x, 200f, ref y);
            if (DebugViewSettings.showTpsCounter) GlobalControlsUtility.DrawTpsCounter(x, 200f, ref y);
            if (DebugViewSettings.showFpsCounter) GlobalControlsUtility.DrawFpsCounter(x, 200f, ref y);
            if (Prefs.ShowRealtimeClock) GlobalControlsUtility.DoRealtimeClock(x, 200f, ref y);
            TimedDetectionRaids raids = map.Parent?.GetComponent<TimedDetectionRaids>();
            if (raids != null && raids.NextRaidCountdownActiveAndVisible)
            {
                Rect r = new Rect(x, y - 26f, 193f, 26f);
                Text.Anchor = TextAnchor.MiddleRight;
                DoCountdownTimer(r, raids);
                Text.Anchor = TextAnchor.UpperLeft;
                y -= 26f;
            }
            y -= 10f;
            Find.LetterStack.LettersOnGUI(y);
            return false;
        }
    }
}
