using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldReplicaMissionsBlueprints
{
    [DefOf]
    public static class MBJobDefOf
    {
        public static JobDef Replica_TakeFromShuttle;

        static MBJobDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MBJobDefOf));
        }
    }

    // Crew members take what they need out of their shuttle.
    public static class ShuttleSupplies
    {
        private static MissionsBlueprintsSettings S => RimWorldReplicaMissionsBlueprintsMod.Settings;

        // The shuttle on this pawn's map whose crew includes the pawn and that lets its crew use its supplies.
        public static CompShuttleMission CrewShuttleFor(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Faction != Faction.OfPlayer) return null;
            List<Thing> list = pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Transporter);
            for (int i = 0; i < list.Count; i++)
            {
                CompShuttleMission comp = list[i].TryGetComp<CompShuttleMission>();
                if (comp != null && comp.crewMayUseSupplies && comp.crew.Contains(pawn)) return comp;
            }
            return null;
        }

        public static Job TakeJob(Pawn pawn, CompShuttleMission comp, Thing item, int count)
        {
            if (item == null || count <= 0) return null;
            if (comp.parent.IsForbidden(pawn) || !pawn.CanReach(comp.parent, PathEndMode.Touch, Danger.Deadly)) return null;
            Job job = JobMaker.MakeJob(MBJobDefOf.Replica_TakeFromShuttle, comp.parent, item);
            job.count = Mathf.Min(count, item.stackCount);
            return job;
        }

        public static Thing FindAboard(CompShuttleMission comp, ThingDef def)
        {
            foreach (Thing t in comp.Transporter.innerContainer)
            {
                if (t.def == def) return t;
            }
            return null;
        }

        public static bool HasEdibleFood(Pawn pawn)
        {
            foreach (Thing t in pawn.inventory.innerContainer)
            {
                if (t.def.IsNutritionGivingIngestible && !t.def.IsDrug && pawn.WillEat(t)) return true;
            }
            return false;
        }

        // ---- Food ----
        [HarmonyPatch(typeof(JobGiver_GetFood), "TryGiveJob")]
        public static class FoodPatch
        {
            public static void Postfix(Pawn pawn, ref Job __result)
            {
                if (!S.crewUsesShuttleFood || pawn?.needs?.food == null || !pawn.Spawned) return;
                if (pawn.needs.food.CurCategory < HungerCategory.Hungry) return;
                if (__result != null)
                {
                    // Keep the game's choice at home, and whenever the pawn is eating what they carry.
                    if (pawn.Map.IsPlayerHome || !S.preferShuttleFoodAway) return;
                    if (__result.targetA.Thing?.ParentHolder is Pawn_InventoryTracker) return;
                }
                if (HasEdibleFood(pawn)) return; // they'll eat that next
                CompShuttleMission comp = CrewShuttleFor(pawn);
                if (comp == null) return;

                Thing best = null;
                foreach (Thing t in comp.Transporter.innerContainer)
                {
                    if (t is Pawn || !t.def.IsNutritionGivingIngestible || t.def.IsDrug) continue;
                    if (!pawn.WillEat(t)) continue;
                    if (best == null || t.def.ingestible.preferability > best.def.ingestible.preferability) best = t;
                }
                if (best == null) return;
                float each = FoodUtility.NutritionForEater(pawn, best);
                int count = Mathf.Max(1, FoodUtility.WillIngestStackCountOf(pawn, best.def, each));
                Job job = TakeJob(pawn, comp, best, count);
                if (job != null) __result = job;
            }
        }

        // ---- Medicine and other "carry in inventory" items ----
        [HarmonyPatch(typeof(JobGiver_TakeForInventoryStock), "TryGiveJob")]
        public static class InventoryStockPatch
        {
            private static readonly Dictionary<Pawn, int> nextCheck = new Dictionary<Pawn, int>();

            public static void Postfix(Pawn pawn, ref Job __result)
            {
                if (__result != null || !S.crewUsesShuttleStock || pawn?.inventoryStock == null || pawn.inventory.UnloadEverything) return;
                int now = Find.TickManager.TicksGame;
                if (nextCheck.TryGetValue(pawn, out int at) && now < at) return;
                nextCheck[pawn] = now + 600;
                CompShuttleMission comp = CrewShuttleFor(pawn);
                if (comp == null) return;
                foreach (InventoryStockEntry entry in pawn.inventoryStock.stockEntries.Values)
                {
                    int have = pawn.inventory.Count(entry.thingDef);
                    if (have >= entry.count) continue;
                    Thing item = FindAboard(comp, entry.thingDef);
                    Job job = TakeJob(pawn, comp, item, entry.count - have);
                    if (job != null)
                    {
                        __result = job;
                        return;
                    }
                }
            }
        }

        // ---- Scheduled drugs ----
        [HarmonyPatch(typeof(JobGiver_TakeDrugsForDrugPolicy), "TryGiveJob")]
        public static class DrugPatch
        {
            public static void Postfix(Pawn pawn, ref Job __result)
            {
                if (__result != null || !S.crewUsesShuttleDrugs) return;
                DrugPolicy policy = pawn?.drugs?.CurrentPolicy;
                if (policy == null) return;
                CompShuttleMission comp = CrewShuttleFor(pawn);
                if (comp == null) return;
                for (int i = 0; i < policy.Count; i++)
                {
                    ThingDef drug = policy[i].drug;
                    if (!pawn.drugs.ShouldTryToTakeScheduledNow(drug)) continue;
                    Thing item = FindAboard(comp, drug);
                    Job job = TakeJob(pawn, comp, item, 1);
                    if (job != null)
                    {
                        __result = job;
                        return;
                    }
                }
            }
        }
    }

    // Walk to the shuttle and move job.count of the item (targetB, inside the shuttle) into the pawn's inventory.
    public class JobDriver_TakeFromShuttle : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil wait = Toils_General.Wait(30);
            wait.WithProgressBarToilDelay(TargetIndex.A);
            yield return wait;
            Toil take = ToilMaker.MakeToil("TakeFromShuttle");
            take.initAction = () =>
            {
                CompTransporter transporter = TargetThingA.TryGetComp<CompTransporter>();
                Thing item = job.targetB.Thing;
                if (transporter == null || item == null || !transporter.innerContainer.Contains(item))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                int n = Mathf.Min(job.count, item.stackCount);
                transporter.innerContainer.TryTransferToContainer(item, pawn.inventory.innerContainer, n);
            };
            take.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return take;
        }
    }
}
