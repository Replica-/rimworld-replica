using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // The shuttle's own "Set to load" window is the mission editor:
    // - it opens with the remembered crew and missing supplies ticked,
    // - Accept saves what was picked as the shuttle's mission,
    // - two options are added beside the buttons.
    public static class LoadDialogMission
    {
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, List<CompTransporter>> transportersRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, List<CompTransporter>>("transporters");
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, List<TransferableOneWay>> transferablesRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, List<TransferableOneWay>>("transferables");
        private static readonly System.Reflection.MethodInfo countChanged = AccessTools.Method(typeof(Dialog_LoadTransporters), "CountToTransferChanged");

        // Windows already pre-filled, so Reset still clears everything.
        private static readonly ConditionalWeakTable<Dialog_LoadTransporters, object> prefilled = new ConditionalWeakTable<Dialog_LoadTransporters, object>();

        public static CompShuttleMission MissionOf(Dialog_LoadTransporters dialog)
        {
            List<CompTransporter> transporters = transportersRef(dialog);
            if (transporters == null || transporters.Count != 1) return null;
            return transporters[0].parent?.TryGetComp<CompShuttleMission>();
        }

        [HarmonyPatch(typeof(Dialog_LoadTransporters), "CalculateAndRecacheTransferables")]
        public static class Prefill
        {
            public static void Postfix(Dialog_LoadTransporters __instance)
            {
                if (prefilled.TryGetValue(__instance, out _)) return;
                prefilled.Add(__instance, null);
                CompShuttleMission comp = MissionOf(__instance);
                if (comp == null || !comp.HasMission || comp.Transporter.LoadingInProgressOrReadyToLaunch) return;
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

        // Accept: remember the picks (everything ticked, including what's already aboard).
        [HarmonyPatch(typeof(Dialog_LoadTransporters), "TryAccept")]
        public static class SaveOnAccept
        {
            public static void Postfix(Dialog_LoadTransporters __instance, bool __result)
            {
                if (!__result) return;
                CompShuttleMission comp = MissionOf(__instance);
                List<TransferableOneWay> transferables = transferablesRef(__instance);
                if (comp == null || transferables == null) return;

                var pawns = new List<Pawn>();
                var counts = new Dictionary<ThingDef, int>();
                foreach (TransferableOneWay tr in transferables)
                {
                    if (tr.CountToTransfer <= 0 || !tr.HasAnyThing) continue;
                    if (tr.AnyThing is Pawn)
                    {
                        pawns.AddRange(tr.things.OfType<Pawn>().Take(tr.CountToTransfer));
                        continue;
                    }
                    counts.TryGetValue(tr.ThingDef, out int n);
                    counts[tr.ThingDef] = n + tr.CountToTransfer;
                }
                comp.SetMission(pawns, counts.Select(kv => new SupplyEntry { def = kv.Key, count = kv.Value }));
            }
        }

        // The two options, between Cancel and Reset.
        [HarmonyPatch(typeof(Dialog_LoadTransporters), "DoBottomButtons")]
        public static class Options
        {
            public static void Postfix(Dialog_LoadTransporters __instance, Rect rect)
            {
                CompShuttleMission comp = MissionOf(__instance);
                if (comp == null) return;
                float left = 175f;
                float right = rect.width / 2f - 80f - 15f;
                if (right - left < 120f) return;
                float y = rect.height - 55f - 17f;
                Rect r1 = new Rect(left, y - 2f, right - left, 22f);
                Rect r2 = new Rect(left, y + 20f, right - left, 22f);
                Text.Font = GameFont.Small;
                Widgets.CheckboxLabeled(r1, "Remember as mission", ref comp.rememberMission);
                TooltipHandler.TipRegion(r1, "When you press Accept, save the crew and items picked here as this shuttle's mission. Next time this window opens with them already ticked (only what's missing from the shuttle).\n\nUntick to forget the mission.");
                Widgets.CheckboxLabeled(r2, "Crew use shuttle supplies", ref comp.crewMayUseSupplies);
                TooltipHandler.TipRegion(r2, "While on the same map as the shuttle, the pawns in its mission take food, medicine (and other \"carry in inventory\" items) and scheduled drugs from it when they need them. See Mod Settings for details.");
            }
        }

        // ---- "Automatically select travel supplies", at the top of the Items tab (where Form Caravan has it) ----

        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, TransferableOneWayWidget> itemsTransferRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, TransferableOneWayWidget>("itemsTransfer");
        private const float AutoRowHeight = 35f;
        private static Dialog_LoadTransporters drawing;

        [HarmonyPatch(typeof(Dialog_LoadTransporters), nameof(Dialog_LoadTransporters.DoWindowContents))]
        public static class MakeRoom
        {
            public static void Prefix(Dialog_LoadTransporters __instance)
            {
                drawing = null;
                if (MissionOf(__instance) == null) return;
                TransferableOneWayWidget items = itemsTransferRef(__instance);
                if (items == null) return;
                items.extraHeaderSpace = AutoRowHeight;
                drawing = __instance;
            }

            public static void Postfix() => drawing = null;
        }

        [HarmonyPatch(typeof(TransferableOneWayWidget), nameof(TransferableOneWayWidget.OnGUI), new[] { typeof(Rect), typeof(bool) }, new[] { ArgumentType.Normal, ArgumentType.Out })]
        public static class AutoSupplyRow
        {
            public static void Postfix(TransferableOneWayWidget __instance, Rect inRect)
            {
                Dialog_LoadTransporters dialog = drawing;
                if (dialog == null || __instance != itemsTransferRef(dialog)) return;
                CompShuttleMission comp = MissionOf(dialog);
                if (comp == null) return;

                Rect row = new Rect(inRect.x, inRect.y + 37f, inRect.width, AutoRowHeight);
                Rect box = new Rect(row.x, row.y + 5f, 340f, 24f);
                bool auto = comp.autoSelectSupplies;
                Widgets.CheckboxLabeled(box, "Automatically select travel supplies", ref auto, placeCheckboxNearText: true);
                TooltipHandler.TipRegion(box, "Pick food and medicine for whoever is selected, for the number of days on the right: enough food for each pawn (food that won't spoil first), 2 medicine per person and hemogen for hemogenic pawns, within the shuttle's mass limit. Anything already aboard counts.\n\nIt re-picks when you change who's going or the days; you can still adjust food and medicine by hand afterwards.");
                if (auto != comp.autoSelectSupplies)
                {
                    comp.autoSelectSupplies = auto;
                    AutoTravelSupplies.Invalidate(dialog);
                }
                if (comp.autoSelectSupplies)
                {
                    // "Target days: [ 7 ]"
                    Rect label = new Rect(box.xMax + 20f, row.y + 5f, 90f, 24f);
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(label, "Target days:");
                    Text.Anchor = TextAnchor.UpperLeft;
                    TooltipHandler.TipRegion(label, "How many days of food to pack for (1 to 60).");
                    if (daysBufferFor != comp)
                    {
                        daysBufferFor = comp;
                        daysBuffer = Mathf.RoundToInt(comp.supplyDays).ToString();
                    }
                    int days = Mathf.RoundToInt(comp.supplyDays);
                    Widgets.TextFieldNumeric(new Rect(label.xMax + 4f, row.y + 5f, 50f, 24f), ref days, ref daysBuffer, 1f, 60f);
                    if (days != Mathf.RoundToInt(comp.supplyDays))
                    {
                        comp.supplyDays = days;
                        AutoTravelSupplies.Invalidate(dialog);
                    }
                }
            }

            private static CompShuttleMission daysBufferFor;
            private static string daysBuffer;
        }
    }
}
