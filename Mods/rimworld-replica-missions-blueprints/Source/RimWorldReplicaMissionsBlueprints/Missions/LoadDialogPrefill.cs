using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // Opening the shuttle's own load window starts with the mission's crew and missing supplies ticked.
    [HarmonyPatch(typeof(Dialog_LoadTransporters), "CalculateAndRecacheTransferables")]
    public static class LoadDialogPrefill
    {
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, List<CompTransporter>> transportersRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, List<CompTransporter>>("transporters");
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, List<TransferableOneWay>> transferablesRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, List<TransferableOneWay>>("transferables");
        private static readonly System.Reflection.MethodInfo countChanged = AccessTools.Method(typeof(Dialog_LoadTransporters), "CountToTransferChanged");

        public static void Postfix(Dialog_LoadTransporters __instance)
        {
            List<CompTransporter> transporters = transportersRef(__instance);
            if (transporters == null || transporters.Count != 1 || transporters[0].LoadingInProgressOrReadyToLaunch) return;
            CompShuttleMission comp = transporters[0].parent.TryGetComp<CompShuttleMission>();
            if (comp == null || !comp.HasMission) return;
            List<TransferableOneWay> transferables = transferablesRef(__instance);
            if (transferables == null) return;

            foreach (TransferableOneWay tr in transferables)
            {
                if (tr.AnyThing is Pawn p && comp.crew.Contains(p) && tr.CountToTransfer == 0 && tr.CanAdjustTo(1).Accepted)
                {
                    tr.AdjustTo(1);
                }
            }
            foreach (SupplyEntry s in comp.supplies)
            {
                int need = s.count - comp.CountAboard(s.def);
                foreach (TransferableOneWay tr in transferables)
                {
                    if (need <= 0) break;
                    if (!tr.HasAnyThing || tr.ThingDef != s.def || tr.AnyThing is Pawn) continue;
                    int add = Mathf.Min(need, tr.MaxCount - tr.CountToTransfer);
                    if (add <= 0 || !tr.CanAdjustTo(tr.CountToTransfer + add).Accepted) continue;
                    tr.AdjustTo(tr.CountToTransfer + add);
                    need -= add;
                }
            }
            countChanged?.Invoke(__instance, null);
        }
    }
}
