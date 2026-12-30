using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Rescue
{
    public class JobGiver_FreePerson : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!CarryUtility.CanCarryOff(pawn)
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Rescue plan)
                || !plan.Worker.AllTargets(pawn.Map, pawn.Faction)
                    .Where(person => pawn.CanReserve(person) && pawn.CanReach(person, PathEndMode.Touch, Danger.Deadly, mode: TraverseMode.NoPassClosedDoors))
                    .TryMinBy(person => person.Position.DistanceToSquared(pawn.Position), out Thing closest))
            {
                return null;
            }
            return JobMaker.MakeJob(RescueDefOf.RR_FreePerson, closest);
        }
    }

    public class JobGiver_CarryFreedPerson : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!CarryUtility.CanCarryOff(pawn)
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Rescue plan)
                || !plan.PeopleToCarry(pawn.Map)
                    .Where(person => pawn.CanReserveAndReach(person, PathEndMode.ClosestTouch, Danger.Deadly))
                    .TryMinBy(person => person.Position.DistanceToSquared(pawn.Position), out Pawn closest)
                || !EscapeUtility.CanWalkOut(pawn)
                || !EscapeUtility.TryFindExit(pawn, out IntVec3 exit))
            {
                return null;
            }
            Job job = JobMaker.MakeJob(JobDefOf.CarryDownedPawnToExit, closest, exit);
            job.count = 1;
            return job;
        }
    }
}
