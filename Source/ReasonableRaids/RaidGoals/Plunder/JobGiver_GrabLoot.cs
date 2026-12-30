using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Plunder
{
    /// <summary>Steals the best loot nearby, but only close to the stash, so raiders don't leave with the first thing they walk past.</summary>
    public class JobGiver_GrabLoot : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!CarryUtility.CanCarryOff(pawn)
                || !pawn.Position.InHorDistOf(pawn.mindState.duty.focus.Cell, RaidGoalWorker_Targeted.SpotRadius)
                || GenAI.InDangerousCombat(pawn)
                || !EscapeUtility.CanWalkOut(pawn)
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Plunder plan)
                || !plan.Worker.TryFindLootFor(pawn, out Thing loot)
                || !EscapeUtility.TryFindExit(pawn, out IntVec3 exit))
            {
                return null;
            }
            Job job = JobMaker.MakeJob(JobDefOf.Steal, loot, exit);
            job.count = Mathf.Max(1, Mathf.Min(loot.stackCount, (int)(pawn.GetStatValue(StatDefOf.CarryingCapacity) / loot.def.VolumePerUnit)));
            return job;
        }
    }
}
