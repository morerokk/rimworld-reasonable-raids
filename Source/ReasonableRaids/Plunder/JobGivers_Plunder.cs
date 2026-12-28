using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Plunder
{
    /// <summary>Steals the best loot nearby, but only close to the stash, so raiders don't leave with the first thing they walk past.</summary>
    public class JobGiver_GrabLoot : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!pawn.RaceProps.Humanlike
                || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
                || !pawn.Position.InHorDistOf(pawn.mindState.duty.focus.Cell, RaidGoalWorker_Targeted.SpotRadius)
                || GenAI.InDangerousCombat(pawn)
                || !pawn.CanReachMapEdge()
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Plunder plan)
                || !plan.Worker.TryFindLootFor(pawn, out Thing loot)
                || !RCellFinder.TryFindBestExitSpot(pawn, out IntVec3 exit))
            {
                return null;
            }
            Job job = JobMaker.MakeJob(JobDefOf.Steal, loot, exit);
            job.count = Mathf.Max(1, Mathf.Min(loot.stackCount, (int)(pawn.GetStatValue(StatDefOf.CarryingCapacity) / loot.def.VolumePerUnit)));
            return job;
        }
    }

    /// <summary>
    /// Raiders who landed in drop pods can be inside a closed base. They can get to the stash, but not out with the loot,
    /// so they break an exit first.
    /// </summary>
    public class JobGiver_BreakOut : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn.CanReachMapEdge()
                || !pawn.CanReach(pawn.mindState.duty.focus.Cell, PathEndMode.OnCell, Danger.Deadly)
                || !RCellFinder.TryFindBestExitSpot(pawn, out IntVec3 exit, TraverseMode.PassAllDestroyableThings))
            {
                return null;
            }
            using PawnPath path = pawn.Map.pathFinder.FindPathNow(pawn.Position, exit, TraverseParms.For(pawn, Danger.Deadly, TraverseMode.PassAllDestroyableThings));
            Thing blocker = path.FirstBlockingBuilding(out IntVec3 cellBefore, pawn);
            return blocker == null ? null : DigUtility.PassBlockerJob(pawn, blocker, cellBefore, canMineMineables: true, canMineNonMineables: true);
        }
    }
}
