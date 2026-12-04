using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaMissionsBlueprints
{
    // "Automatically select travel supplies" for the shuttle's Set to load window, like Form Caravan has.
    // A shuttle has no route when it's loaded, so supplies are picked for a number of days instead.
    public static class AutoTravelSupplies
    {
        private static readonly AccessTools.FieldRef<Dialog_LoadTransporters, List<TransferableOneWay>> transferablesRef =
            AccessTools.FieldRefAccess<Dialog_LoadTransporters, List<TransferableOneWay>>("transferables");
        private static readonly System.Reflection.MethodInfo countChanged = AccessTools.Method(typeof(Dialog_LoadTransporters), "CountToTransferChanged");
        private static readonly System.Reflection.MethodInfo massUsageGetter = AccessTools.PropertyGetter(typeof(Dialog_LoadTransporters), "MassUsage");
        private static readonly System.Reflection.MethodInfo massCapacityGetter = AccessTools.PropertyGetter(typeof(Dialog_LoadTransporters), "MassCapacity");

        private const int MedicinePerPerson = 2;

        // What the supplies were last picked for, per open window: re-pick only when this changes,
        // so food and medicine can still be adjusted by hand afterwards.
        private class State { public string key; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Dialog_LoadTransporters, State> states =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Dialog_LoadTransporters, State>();

        public static bool Active(CompShuttleMission comp) => comp != null && comp.autoSelectSupplies && comp.Transporter != null;

        // Force a re-pick next frame (the checkbox or the days changed).
        public static void Invalidate(Dialog_LoadTransporters dialog) => states.GetOrCreateValue(dialog).key = null;

        private static bool IsMedicine(ThingDef d) => d.IsMedicine;
        private static bool IsFood(ThingDef d) => d.IsNutritionGivingIngestible && !d.IsDrug && !d.IsCorpse && d != ThingDefOf.HemogenPack;

        [HarmonyPatch(typeof(Dialog_LoadTransporters), nameof(Dialog_LoadTransporters.DoWindowContents))]
        public static class OnGUI
        {
            public static void Postfix(Dialog_LoadTransporters __instance)
            {
                CompShuttleMission comp = LoadDialogMission.MissionOf(__instance);
                if (!Active(comp)) return;
                List<TransferableOneWay> all = transferablesRef(__instance);
                if (all == null) return;
                List<Pawn> pawns = TransferableUtility.GetPawnsFromTransferables(all);
                string key = comp.supplyDays.ToString("0") + "|" + string.Join(",", pawns.Select(p => p.thingIDNumber).OrderBy(i => i));
                State state = states.GetOrCreateValue(__instance);
                if (state.key == key) return;
                state.key = key;
                try
                {
                    Select(__instance, comp);
                }
                catch (System.Exception e)
                {
                    Log.Warning("[RimWorld Replica Missions & Blueprints] Couldn't pick travel supplies: " + e.Message);
                }
                countChanged?.Invoke(__instance, null);
            }
        }

        private static void Select(Dialog_LoadTransporters dialog, CompShuttleMission comp)
        {
            List<TransferableOneWay> all = transferablesRef(dialog);
            if (all == null) return;
            var medicine = all.Where(t => t.HasAnyThing && t.ThingDef.category != ThingCategory.Pawn && IsMedicine(t.ThingDef)).ToList();
            var food = all.Where(t => t.HasAnyThing && t.ThingDef.category != ThingCategory.Pawn && IsFood(t.ThingDef)).ToList();
            var hemogen = ModsConfig.BiotechActive ? all.Where(t => t.HasAnyThing && t.ThingDef == ThingDefOf.HemogenPack).ToList() : new List<TransferableOneWay>();
            // Start from what's already aboard (loading may have started); that can't be taken off here anyway.
            ThingOwner aboard = comp.Transporter.innerContainer;
            int Aboard(TransferableOneWay t) => t.things.Where(x => aboard.Contains(x)).Sum(x => x.stackCount);
            foreach (TransferableOneWay t in medicine.Concat(food).Concat(hemogen)) t.AdjustTo(Aboard(t));
            countChanged?.Invoke(dialog, null); // refresh the mass figures before adding

            List<Pawn> pawns = TransferableUtility.GetPawnsFromTransferables(all);
            if (pawns.Count == 0) return;
            float massLeft = (float)massCapacityGetter.Invoke(dialog, null) - (float)massUsageGetter.Invoke(dialog, null);
            float days = comp.supplyDays;
            int medicineAboard = medicine.Sum(t => t.CountToTransfer);
            int hemogenAboard = hemogen.Sum(t => t.CountToTransfer);
            float nutritionAboard = food.Sum(t => t.CountToTransfer * t.ThingDef.GetStatValueAbstract(StatDefOf.Nutrition));

            // Medicine first, it's light and matters most.
            foreach (Pawn p in pawns.Where(p => p.RaceProps.Humanlike && !p.IsPrisoner))
            {
                for (int i = 0; i < MedicinePerPerson; i++)
                {
                    if (medicineAboard > 0)
                    {
                        medicineAboard--;
                        continue;
                    }
                    TransferableOneWay best = medicine
                        .Where(t => t.CountToTransfer < t.MaxCount && MedicalCareUtility.AllowsMedicine(p.playerSettings?.medCare ?? MedicalCareCategory.Best, t.ThingDef))
                        .OrderByDescending(t => t.ThingDef.GetStatValueAbstract(StatDefOf.MedicalPotency))
                        .FirstOrDefault();
                    if (best == null) break;
                    if (!Add(best, 1, ref massLeft)) break;
                }
            }

            // Hemogen for hemogenic pawns: one pack every two days, like caravans.
            if (hemogen.Count > 0)
            {
                foreach (Pawn p in pawns.Where(p => p.genes?.GetFirstGeneOfType<Gene_Hemogen>() != null))
                {
                    int packs = Mathf.CeilToInt(days / 2f);
                    int credit = Mathf.Min(packs, hemogenAboard);
                    packs -= credit;
                    hemogenAboard -= credit;
                    foreach (TransferableOneWay t in hemogen)
                    {
                        int n = Mathf.Min(packs, t.MaxCount - t.CountToTransfer);
                        if (n > 0 && Add(t, n, ref massLeft)) packs -= n;
                        if (packs <= 0) break;
                    }
                }
            }

            // Food: enough nutrition for each eater for the trip, people first.
            foreach (Pawn p in pawns.OrderByDescending(p => p.RaceProps.Humanlike))
            {
                Need_Food need = p.needs?.food;
                if (need == null || !p.RaceProps.EatsFood || need.MaxLevel <= 0f) continue;
                float perDay = need.FoodFallPerTickAssumingCategory(HungerCategory.Fed, ignoreMalnutrition: true) * 60000f;
                float wanted = perDay * days;
                float credit = Mathf.Min(wanted, nutritionAboard);
                wanted -= credit;
                nutritionAboard -= credit;
                int guard = 0;
                while (wanted > 0.01f && guard++ < 20)
                {
                    TransferableOneWay best = food
                        .Where(t => t.CountToTransfer < t.MaxCount && p.WillEat(t.ThingDef))
                        .OrderByDescending(t => FoodScore(p, t.ThingDef, days))
                        .FirstOrDefault();
                    if (best == null) break;
                    float each = best.ThingDef.GetStatValueAbstract(StatDefOf.Nutrition);
                    if (each <= 0f) break;
                    int n = Mathf.Min(best.MaxCount - best.CountToTransfer, Mathf.CeilToInt(wanted / each));
                    float mass = best.ThingDef.BaseMass;
                    if (mass > 0f) n = Mathf.Min(n, Mathf.FloorToInt(massLeft / mass));
                    if (n <= 0 || !Add(best, n, ref massLeft)) break;
                    wanted -= n * each;
                }
            }
        }

        // Won't spoil during the trip first, then (for people) the nicest food, then the most nutrition per kg.
        private static float FoodScore(Pawn p, ThingDef def, float days)
        {
            float score = 0f;
            CompProperties_Rottable rot = def.GetCompProperties<CompProperties_Rottable>();
            if (rot == null || rot.daysToRotStart >= days) score += 1000f;
            if (p.RaceProps.Humanlike && def.ingestible != null) score += (int)def.ingestible.preferability * 20f;
            float mass = Mathf.Max(0.01f, def.BaseMass);
            score += Mathf.Min(50f, def.GetStatValueAbstract(StatDefOf.Nutrition) / mass);
            return score;
        }

        private static bool Add(TransferableOneWay t, int n, ref float massLeft)
        {
            if (n <= 0) return false;
            float mass = t.ThingDef.BaseMass * n;
            if (mass > massLeft + 0.001f) return false;
            int to = t.CountToTransfer + n;
            if (!t.CanAdjustTo(to).Accepted) return false;
            t.AdjustTo(to);
            massLeft -= mass;
            return true;
        }
    }
}
