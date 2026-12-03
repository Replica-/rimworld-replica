using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Draws the box behind each colonist-bar group with the chosen colour and opacity
    // (the game uses grey at 40%).
    [HarmonyPatch(typeof(ColonistBarColonistDrawer), nameof(ColonistBarColonistDrawer.DrawGroupFrame))]
    public static class GroupFrameDrawPatch
    {
        private static readonly Func<ColonistBarColonistDrawer, int, Rect> GroupFrameRect =
            AccessTools.MethodDelegate<Func<ColonistBarColonistDrawer, int, Rect>>(
                AccessTools.Method(typeof(ColonistBarColonistDrawer), "GroupFrameRect"));

        public static bool Prefix(ColonistBarColonistDrawer __instance, int group)
        {
            ReplicaSettings s = RimWorldReplicaMod.Settings;
            if (s.groupFrameOpacity <= 0f)
            {
                return false;
            }
            Rect rect = GroupFrameRect(__instance, group);
            Map map = Find.ColonistBar.Entries.Find(x => x.group == group).map;
            // Same as the game: groups for other maps (or caravans) are a bit fainter.
            bool focused = map == null ? WorldRendererUtility.WorldSelected : map == Find.CurrentMap && !WorldRendererUtility.WorldSelected;
            Color c = s.groupFrameColour;
            c.a = s.groupFrameOpacity * (focused ? 1f : 0.75f);
            Widgets.DrawRectFast(rect, c);
            return false;
        }
    }
}
