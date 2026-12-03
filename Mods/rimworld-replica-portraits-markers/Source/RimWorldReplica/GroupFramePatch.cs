using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // The game draws every group frame from the top of the screen down. For the groups on the
    // row below the colonists, start the frame at that group's own top instead, so it doesn't
    // cover the colonist portraits above it.
    [HarmonyPatch(typeof(ColonistBarColonistDrawer), "GroupFrameRect")]
    public static class GroupFramePatch
    {
        public static void Postfix(int group, ref Rect __result)
        {
            if (!ColonistBarPatch.BelowGroups.Contains(group))
            {
                return;
            }
            ColonistBar bar = Find.ColonistBar;
            List<ColonistBar.Entry> entries = bar.Entries;
            List<Vector2> drawLocs = bar.DrawLocs;
            float top = float.MaxValue;
            for (int i = 0; i < entries.Count && i < drawLocs.Count; i++)
            {
                if (entries[i].group == group)
                {
                    top = Mathf.Min(top, drawLocs[i].y);
                }
            }
            if (top != float.MaxValue)
            {
                __result.yMin = top - 12f * bar.Scale;
            }
        }
    }
}
