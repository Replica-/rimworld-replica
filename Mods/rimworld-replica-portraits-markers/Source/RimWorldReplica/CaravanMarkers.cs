using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Markers on the Form Caravan screen: icons on each pawn row, and a "Markers" sort option.
    public static class CaravanMarkers
    {
        private static ReplicaSettings S => RimWorldReplicaMod.Settings;
        private static readonly List<Marker> tmp = new List<Marker>();

        // The pawn's markers that show on the caravan screen, in the settings list order (highest priority first).
        public static List<Marker> For(Pawn pawn)
        {
            tmp.Clear();
            MarkerComponent comp = MarkerComponent.Instance;
            if (comp == null || pawn == null) return tmp;
            List<Marker> all = comp.MarkersFor(pawn);
            foreach (Marker m in S.markers)
            {
                if (m.onCaravan && all.Contains(m)) tmp.Add(m);
            }
            return tmp;
        }

        // Lower = sorted first. Pawns rank by their highest-priority marker; pawns without markers go last.
        public static int Rank(Transferable t)
        {
            if (!(t?.AnyThing is Pawn pawn)) return int.MaxValue;
            List<Marker> list = For(pawn);
            if (list.Count == 0) return int.MaxValue;
            // Several markers of the same top priority: more markers first.
            return S.markers.IndexOf(list[0]) * 100 + (99 - Mathf.Min(list.Count, 99));
        }
    }

    public class TransferableComparer_Markers : TransferableComparer
    {
        public override int Compare(Transferable lhs, Transferable rhs)
        {
            return CaravanMarkers.Rank(lhs).CompareTo(CaravanMarkers.Rank(rhs));
        }
    }

    [DefOf]
    public static class ReplicaSorterDefOf
    {
        public static TransferableSorterDef Replica_Markers;

        static ReplicaSorterDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ReplicaSorterDefOf));
        }
    }

    // Icons on each pawn row, just left of the game's own extra icons (bonded, rideable and so on).
    [HarmonyPatch(typeof(TransferableUIUtility), nameof(TransferableUIUtility.DoExtraIcons))]
    public static class CaravanRowMarkersPatch
    {
        public static void Postfix(Transferable trad, Rect rect, ref float curX)
        {
            ReplicaSettings s = RimWorldReplicaMod.Settings;
            if (!s.markersOnCaravan || !(trad?.AnyThing is Pawn pawn)) return;
            if (!Find.WindowStack.IsOpen<Dialog_FormCaravan>() && !Find.WindowStack.IsOpen<Dialog_LoadTransporters>()) return;
            List<Marker> list = CaravanMarkers.For(pawn);
            if (list.Count == 0) return;

            float size = Mathf.Min(24f, rect.height - 4f);
            float gap = 2f;
            float total = list.Count * size + (list.Count - 1) * gap;
            float x = curX - total - 4f;
            float y = (rect.height - size) / 2f;
            foreach (Marker m in list)
            {
                MarkerDraw.DrawMarker(new Rect(x, y, size, size), m, 1f, true);
                x += size + gap;
            }
            curX -= total + 6f;
        }
    }

    // Make "Markers" the first sort on the pawns tab when the screen opens (or is reset).
    [HarmonyPatch(typeof(Dialog_FormCaravan), "CalculateAndRecacheTransferables")]
    public static class CaravanDefaultSortPatch
    {
        private static readonly AccessTools.FieldRef<Dialog_FormCaravan, TransferableOneWayWidget> pawnsTransfer =
            AccessTools.FieldRefAccess<Dialog_FormCaravan, TransferableOneWayWidget>("pawnsTransfer");
        private static readonly AccessTools.FieldRef<TransferableOneWayWidget, TransferableSorterDef> sorter1 =
            AccessTools.FieldRefAccess<TransferableOneWayWidget, TransferableSorterDef>("sorter1");
        private static readonly AccessTools.FieldRef<TransferableOneWayWidget, TransferableSorterDef> sorter2 =
            AccessTools.FieldRefAccess<TransferableOneWayWidget, TransferableSorterDef>("sorter2");

        public static void Postfix(Dialog_FormCaravan __instance)
        {
            if (!RimWorldReplicaMod.Settings.caravanSortByMarkers || ReplicaSorterDefOf.Replica_Markers == null) return;
            TransferableOneWayWidget widget = pawnsTransfer(__instance);
            if (widget == null) return;
            sorter1(widget) = ReplicaSorterDefOf.Replica_Markers;
            sorter2(widget) = TransferableSorterDefOf.Category; // then colonists, animals, mechs as usual
        }
    }

    // The same default sort for the pawns tab of "Set to load" (shuttles and transport pods).
    [HarmonyPatch(typeof(Dialog_LoadTransporters), "CalculateAndRecacheTransferables")]
    public static class LoadTransportersDefaultSortPatch
    {
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, TransferableOneWayWidget> pawnsTransfer =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, TransferableOneWayWidget>("pawnsTransfer");
        private static readonly AccessTools.FieldRef<TransferableOneWayWidget, TransferableSorterDef> sorter1 =
            AccessTools.FieldRefAccess<TransferableOneWayWidget, TransferableSorterDef>("sorter1");
        private static readonly AccessTools.FieldRef<TransferableOneWayWidget, TransferableSorterDef> sorter2 =
            AccessTools.FieldRefAccess<TransferableOneWayWidget, TransferableSorterDef>("sorter2");

        public static void Postfix(Dialog_LoadTransporters __instance)
        {
            if (!RimWorldReplicaMod.Settings.caravanSortByMarkers || ReplicaSorterDefOf.Replica_Markers == null) return;
            TransferableOneWayWidget widget = pawnsTransfer(__instance);
            if (widget == null) return;
            sorter1(widget) = ReplicaSorterDefOf.Replica_Markers;
            sorter2(widget) = TransferableSorterDefOf.Category;
        }
    }
}
