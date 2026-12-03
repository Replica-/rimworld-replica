using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // After the game rebuilds the colonist bar:
    //  - add the player's mechs and tame animals (next to each map's colonists, or on rows below),
    //  - and, if the player chose a portrait size or rows/columns, lay the bar out ourselves.
    [HarmonyPatch(typeof(ColonistBar), "CheckRecacheEntries")]
    public static class ColonistBarPatch
    {
        private const int UnsetDisplayOrder = -9999999;
        private const float TopY = 21f; // the game's top margin

        private static readonly AccessTools.FieldRef<ColonistBar, bool> EntriesDirty =
            AccessTools.FieldRefAccess<ColonistBar, bool>("entriesDirty");
        private static readonly AccessTools.FieldRef<ColonistBar, List<ColonistBar.Entry>> CachedEntries =
            AccessTools.FieldRefAccess<ColonistBar, List<ColonistBar.Entry>>("cachedEntries");
        private static readonly AccessTools.FieldRef<ColonistBar, List<int>> CachedReorderableGroups =
            AccessTools.FieldRefAccess<ColonistBar, List<int>>("cachedReorderableGroups");
        private static readonly AccessTools.FieldRef<ColonistBar, List<Vector2>> CachedDrawLocs =
            AccessTools.FieldRefAccess<ColonistBar, List<Vector2>>("cachedDrawLocs");
        internal static readonly AccessTools.FieldRef<ColonistBar, float> CachedScale =
            AccessTools.FieldRefAccess<ColonistBar, float>("cachedScale");
        private static readonly AccessTools.FieldRef<ColonistBar, ColonistBarDrawLocsFinder> DrawLocsFinder =
            AccessTools.FieldRefAccess<ColonistBar, ColonistBarDrawLocsFinder>("drawLocsFinder");

        private static readonly List<ColonistBar.Entry> tmpEntries = new List<ColonistBar.Entry>();
        private static readonly List<Pawn> tmpExtra = new List<Pawn>();
        private static readonly List<Vector2> tmpLocs = new List<Vector2>();

        // Groups placed on the extra row(s) below the colonists. Used to fix their frame.
        public static readonly HashSet<int> BelowGroups = new HashSet<int>();

        public static void RefreshBar()
        {
            if (Current.ProgramState == ProgramState.Playing)
            {
                Find.ColonistBar?.MarkColonistsDirty();
            }
        }

        // Remember whether this call is going to rebuild the entries.
        public static void Prefix(ColonistBar __instance, out bool __state)
        {
            __state = EntriesDirty(__instance);
        }

        public static void Postfix(ColonistBar __instance, bool __state)
        {
            if (!__state)
            {
                return;
            }
            BelowGroups.Clear();
            ReplicaSettings settings = RimWorldReplicaMod.Settings;
            if (settings == null || !Find.PlaySettings.showColonistBar)
            {
                return;
            }

            List<ColonistBar.Entry> entries = CachedEntries(__instance);
            bool extras = settings.showMechs || settings.showAnimals;
            bool customLayout = settings.portraitSize > 0f || settings.colonistColumns > 0 || settings.colonistRows > 0;
            bool changed = false;

            int groups = CountGroups(entries);
            if (extras && !settings.showBelow && AddNextTo(entries, settings, out int newGroups))
            {
                groups = newGroups;
                changed = true;
            }

            if (customLayout)
            {
                LayoutMain(__instance, entries, settings);
                changed = true;
            }
            else if (changed)
            {
                DrawLocsFinder(__instance).CalculateDrawLocs(CachedDrawLocs(__instance), out float scale, groups);
                CachedScale(__instance) = scale;
            }

            if (extras && settings.showBelow && AddBelow(__instance, entries, settings))
            {
                changed = true;
            }

            if (changed)
            {
                List<int> reorderable = CachedReorderableGroups(__instance);
                reorderable.Clear();
                for (int j = 0; j < entries.Count; j++)
                {
                    reorderable.Add(-1);
                }
            }
        }

        private static int CountGroups(List<ColonistBar.Entry> entries)
        {
            int groups = 0;
            foreach (ColonistBar.Entry e in entries)
            {
                groups = Mathf.Max(groups, e.group + 1);
            }
            return groups;
        }

        // "Next to" mode: after each map's colonist group, insert a group with its mechs and animals.
        private static bool AddNextTo(List<ColonistBar.Entry> entries, ReplicaSettings settings, out int groups)
        {
            tmpEntries.Clear();
            bool addedAny = false;
            int group = 0;
            int i = 0;
            while (i < entries.Count)
            {
                // Copy one game group, renumbering it (Entry captures its group number).
                int oldGroup = entries[i].group;
                Map map = entries[i].map;
                while (i < entries.Count && entries[i].group == oldGroup)
                {
                    tmpEntries.Add(new ColonistBar.Entry(entries[i].pawn, entries[i].map, group));
                    i++;
                }
                group++;

                // Map groups get a companion group; caravans (map == null) don't.
                if (map != null && CollectExtraPawns(map, settings))
                {
                    foreach (Pawn pawn in tmpExtra)
                    {
                        tmpEntries.Add(new ColonistBar.Entry(pawn, map, group));
                    }
                    group++;
                    addedAny = true;
                }
            }
            tmpExtra.Clear();
            groups = group;
            if (addedAny)
            {
                entries.Clear();
                entries.AddRange(tmpEntries);
            }
            tmpEntries.Clear();
            return addedAny;
        }

        // Custom layout of the main bar: fixed or automatic size, chosen portraits per row,
        // and (with automatic size) shrinking until it fits in the chosen number of rows.
        private static void LayoutMain(ColonistBar bar, List<ColonistBar.Entry> entries, ReplicaSettings settings)
        {
            List<Vector2> drawLocs = CachedDrawLocs(bar);
            int columns = settings.colonistColumns;
            int maxRows = settings.colonistRows;
            float scale = settings.portraitSize > 0f ? settings.portraitSize : 1f;

            if (settings.portraitSize <= 0f)
            {
                // Automatic size: shrink until everything fits within the row limit
                // (or, with no row limit, within the game's usual 1-3 rows for that size).
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    tmpLocs.Clear();
                    Flow(entries, 0, entries.Count, scale, columns, 0, TopY, tmpLocs, out int rows);
                    int allowed = maxRows > 0 ? maxRows : (scale > 0.58f ? 1 : scale > 0.42f ? 2 : 3);
                    if (rows <= allowed || scale < 0.2f)
                    {
                        break;
                    }
                    scale *= 0.95f;
                }
                tmpLocs.Clear();
            }

            drawLocs.Clear();
            Flow(entries, 0, entries.Count, scale, columns, 0, TopY, drawLocs, out _);
            CachedScale(bar) = scale;
        }

        // "Below" mode: mech/animal groups are appended after everything else and laid out
        // in rows underneath, centred, wrapping by the chosen columns, up to the chosen rows.
        private static bool AddBelow(ColonistBar bar, List<ColonistBar.Entry> entries, ReplicaSettings settings)
        {
            List<Vector2> drawLocs = CachedDrawLocs(bar);
            float scale = CachedScale(bar);

            var maps = new List<Map>();
            int group = CountGroups(entries);
            foreach (ColonistBar.Entry entry in entries)
            {
                if (entry.map != null && !maps.Contains(entry.map))
                {
                    maps.Add(entry.map);
                }
            }

            var pending = new List<ColonistBar.Entry>();
            foreach (Map map in maps)
            {
                if (!CollectExtraPawns(map, settings))
                {
                    continue;
                }
                foreach (Pawn pawn in tmpExtra)
                {
                    pending.Add(new ColonistBar.Entry(pawn, map, group));
                }
                BelowGroups.Add(group);
                group++;
            }
            tmpExtra.Clear();
            if (pending.Count == 0)
            {
                return false;
            }

            float rowHeight = (ColonistBar.BaseSize.y + 32f) * scale;
            float y = TopY;
            for (int i = 0; i < drawLocs.Count; i++)
            {
                y = Mathf.Max(y, drawLocs[i].y + rowHeight);
            }
            if (drawLocs.Count > 0)
            {
                y += 12f * scale; // room for the group frames
            }

            int placed = Flow(pending, 0, pending.Count, scale, settings.belowColumns, settings.belowRows, y, drawLocs, out _);
            for (int i = 0; i < placed; i++)
            {
                entries.Add(pending[i]);
            }
            return placed > 0;
        }

        // Places entries[start..end) left to right, starting a new row when the row has `columns`
        // portraits (0 = when the screen is full), centring each row. Stops after `maxRows`
        // rows (0 = no limit). Adds a position per placed entry to outLocs; returns how many fit.
        private static int Flow(List<ColonistBar.Entry> list, int start, int end, float scale, int columns, int maxRows,
            float y, List<Vector2> outLocs, out int rows)
        {
            float cell = (ColonistBar.BaseSize.x + 24f) * scale;
            float gap = 25f * scale;
            float rowHeight = (ColonistBar.BaseSize.y + 32f) * scale;
            float maxWidth = columns > 0 ? UI.screenWidth : UI.screenWidth - 520f;

            int rowStart = outLocs.Count;
            int inRow = 0;
            rows = 1;
            float x = 0f;
            int placed = 0;
            for (int i = start; i < end; i++)
            {
                bool newGroup = i > start && list[i].group != list[i - 1].group;
                float pos = x + (newGroup && inRow > 0 ? gap : 0f);
                bool rowFull = inRow > 0 && ((columns > 0 && inRow >= columns) || pos + cell > maxWidth);
                if (rowFull)
                {
                    if (maxRows > 0 && rows >= maxRows)
                    {
                        break; // out of rows: the rest aren't shown
                    }
                    CentreRow(outLocs, rowStart, x);
                    rowStart = outLocs.Count;
                    y += rowHeight;
                    pos = 0f;
                    inRow = 0;
                    rows++;
                }
                outLocs.Add(new Vector2(pos, y));
                x = pos + cell;
                inRow++;
                placed++;
            }
            CentreRow(outLocs, rowStart, x);
            return placed;
        }

        private static void CentreRow(List<Vector2> drawLocs, int rowStart, float rowWidth)
        {
            float offset = (UI.screenWidth - rowWidth) / 2f;
            for (int i = rowStart; i < drawLocs.Count; i++)
            {
                drawLocs[i] = new Vector2(drawLocs[i].x + offset, drawLocs[i].y);
            }
        }

        private static bool CollectExtraPawns(Map map, ReplicaSettings settings)
        {
            tmpExtra.Clear();
            List<Pawn> pawns = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
            // Mechs first, then animals, so new arrivals start out in that order.
            if (settings.showMechs && ModsConfig.BiotechActive)
            {
                foreach (Pawn pawn in pawns)
                {
                    if (pawn.IsColonyMech && !pawn.Dead && pawn.playerSettings != null)
                    {
                        tmpExtra.Add(pawn);
                    }
                }
            }
            if (settings.showAnimals)
            {
                foreach (Pawn pawn in pawns)
                {
                    if (pawn.IsAnimal && !pawn.Dead && pawn.playerSettings != null
                        && (!settings.onlyNamedAnimals || (pawn.Name != null && !pawn.Name.Numerical)))
                    {
                        tmpExtra.Add(pawn);
                    }
                }
            }
            if (tmpExtra.Count == 0)
            {
                return false;
            }

            // Give newcomers a place at the end, the same way the game does for colonists.
            foreach (Pawn pawn in tmpExtra)
            {
                if (pawn.playerSettings.displayOrder == UnsetDisplayOrder)
                {
                    int max = 0;
                    foreach (Pawn other in tmpExtra)
                    {
                        max = Mathf.Max(max, other.playerSettings.displayOrder);
                    }
                    pawn.playerSettings.displayOrder = max + 1;
                }
            }
            PlayerPawnsDisplayOrderUtility.Sort(tmpExtra);
            return true;
        }
    }
}
