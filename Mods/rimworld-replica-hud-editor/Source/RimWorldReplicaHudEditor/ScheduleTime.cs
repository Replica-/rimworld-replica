using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // Schedule tab: a day/night bar over the hour numbers with an arrow at the current time,
    // and a line through every pawn's row at the current time.
    public static class ScheduleTime
    {
        public const float BarHeight = 7f;
        public const float ArrowSpace = 7f;

        private static readonly Color Night = new Color(0.08f, 0.1f, 0.35f);
        private static readonly Color Day = new Color(0.98f, 0.85f, 0.25f);
        private static readonly Color Dawn = new Color(1f, 0.5f, 0.15f);
        private static readonly Color Line = new Color(1f, 0.25f, 0.2f, 0.9f);

        public static float HourFloat(Map map) => GenLocalDate.HourFloat(map);

        public static Color SkyColour(float glow)
        {
            if (glow < 0.35f) return Color.Lerp(Night, Dawn, glow / 0.35f);
            return Color.Lerp(Dawn, Day, Mathf.Clamp01((glow - 0.35f) / 0.4f));
        }

        public static float Extra => RimWorldReplicaHudEditorMod.Settings.scheduleTimeBar ? BarHeight + ArrowSpace + 2f : 0f;

        public static void DrawHeaderBar(Rect rect)
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            float hourW = rect.width / 24f;
            float now = HourFloat(map);
            int ticksNow = Find.TickManager.TicksAbs;
            Rect bar = new Rect(rect.x, rect.y + ArrowSpace, rect.width, BarHeight);
            for (int h = 0; h < 24; h++)
            {
                int tick = ticksNow + Mathf.RoundToInt((h + 0.5f - now) * 2500f);
                float glow = GenCelestial.CelestialSunGlow(map, tick);
                Widgets.DrawBoxSolid(new Rect(bar.x + h * hourW, bar.y, Mathf.Ceil(hourW), bar.height), SkyColour(glow));
            }
            float x = rect.x + rect.width * (now / 24f);
            // The arrow: a small downward wedge built from shrinking lines.
            GUI.color = Line;
            for (int i = 0; i < 6; i++)
            {
                Widgets.DrawLineHorizontal(x - (5 - i), bar.y - ArrowSpace + i, (5 - i) * 2 + 1);
            }
            Widgets.DrawLineVertical(x, bar.y, bar.height);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(bar, "Now: " + GenLocalDate.HourInteger(map) + "h. Bar colour shows daylight through the day.");
        }

        public static void DrawCellLine(Rect rect)
        {
            Map map = Find.CurrentMap;
            if (map == null) return;
            float x = rect.x + rect.width * (HourFloat(map) / 24f);
            GUI.color = Line;
            Widgets.DrawLineVertical(x, rect.y, rect.height);
            GUI.color = Color.white;
        }
    }

    [HarmonyPatch(typeof(PawnColumnWorker_Timetable), nameof(PawnColumnWorker_Timetable.DoHeader))]
    public static class ScheduleHeaderPatch
    {
        public static void Prefix(ref Rect rect)
        {
            if (!RimWorldReplicaHudEditorMod.Settings.scheduleTimeBar) return;
            ScheduleTime.DrawHeaderBar(new Rect(rect.x, rect.y, rect.width, ScheduleTime.Extra));
            rect.yMin += ScheduleTime.Extra;
        }
    }

    [HarmonyPatch(typeof(PawnColumnWorker_Timetable), nameof(PawnColumnWorker_Timetable.GetMinHeaderHeight))]
    public static class ScheduleHeaderHeightPatch
    {
        public static void Postfix(ref int __result)
        {
            __result += Mathf.CeilToInt(ScheduleTime.Extra);
        }
    }

    [HarmonyPatch(typeof(PawnColumnWorker_Timetable), nameof(PawnColumnWorker_Timetable.DoCell))]
    public static class ScheduleCellPatch
    {
        public static void Postfix(Rect rect, Pawn pawn)
        {
            if (!RimWorldReplicaHudEditorMod.Settings.scheduleTimeLine || pawn?.timetable == null) return;
            ScheduleTime.DrawCellLine(rect);
        }
    }
}
