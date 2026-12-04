using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // The bottom-right controls, with each readout able to be turned off.
    // Runs only when something is turned off; otherwise vanilla draws them.
    [HarmonyPatch(typeof(GlobalControls), nameof(GlobalControls.GlobalControlsOnGUI))]
    public static class ReadoutsPatch
    {
        private static readonly AccessTools.FieldRef<GlobalControls, WidgetRow> RowVisibility =
            AccessTools.FieldRefAccess<GlobalControls, WidgetRow>("rowVisibility");

        private static readonly Func<string> TemperatureString =
            AccessTools.MethodDelegate<Func<string>>(AccessTools.Method(typeof(GlobalControls), "TemperatureString"));

        private static readonly Action<Rect, TimedDetectionRaids> DoCountdownTimer =
            AccessTools.MethodDelegate<Action<Rect, TimedDetectionRaids>>(AccessTools.Method(typeof(GlobalControls), "DoCountdownTimer"));

        public static bool Prefix(GlobalControls __instance, bool __runOriginal)
        {
            if (!__runOriginal) return false;
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            if (s.showPlaySettings && s.showTimeControls && s.showDate && s.showWeather && s.showTemperature && s.showConditions) return true;
            if (Event.current.type == EventType.Layout) return false;

            Map map = Find.CurrentMap;
            float x = UI.screenWidth - 200f;
            float y = UI.screenHeight - 35f;
            GenUI.DrawTextWinterShadow(new Rect(UI.screenWidth - 270, UI.screenHeight - 450, 270f, 450f));
            y -= 4f;
            if (s.showPlaySettings)
            {
                GlobalControlsUtility.DoPlaySettings(RowVisibility(__instance), false, ref y);
                y -= 4f;
            }
            if (s.showTimeControls)
            {
                GlobalControlsUtility.DoTimespeedControls(x, 200f, ref y);
                y -= 4f;
            }
            if (s.showDate) GlobalControlsUtility.DoDate(x, 200f, ref y);
            if (s.showWeather && !map.IsPocketMap)
            {
                Rect weather = new Rect(x - 22f, y - 26f, 230f, 26f);
                map.weatherManager.DoWeatherGUI(weather);
                y -= weather.height;
            }
            if (s.showTemperature)
            {
                Rect temp = new Rect(x - 100f, y - 26f, 293f, 26f);
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(temp, TemperatureString());
                Text.Anchor = TextAnchor.UpperLeft;
                y -= 26f;
            }
            if (s.showConditions)
            {
                float w = 154f;
                float h = map.gameConditionManager.TotalHeightAt(w);
                Rect cond = new Rect(UI.screenWidth - w, y - h, w, h);
                map.gameConditionManager.DoConditionsUI(cond);
                y -= cond.height;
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
