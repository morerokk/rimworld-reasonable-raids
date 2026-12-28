using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>Goes to the closest target, and breaks through walls and doors if there's no open route.</summary>
    public class JobGiver_GoToTarget : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Thing target = PlanOf(pawn)?.ClosestTargetFor(pawn);
            if (target == null)
            {
                return null;
            }
            if (BreakThroughUtility.TryMakeBreakThroughJob(pawn, target.Position) is Job breakThrough)
            {
                return breakThrough;
            }
            if (target is Building building)
            {
                // Turrets without power aren't a threat anymore, so fighting them isn't enough
                return TrashUtility.TrashJob(pawn, building, allowPunchingInert: true);
            }
            if (pawn.CanReachImmediate(target, PathEndMode.Touch))
            {
                return null;
            }
            // Same as vanilla's JobGiver_AIGotoNearestHostile
            Job job = JobMaker.MakeJob(JobDefOf.Goto, target);
            job.intervalScalingTarget = TargetIndex.A;
            job.checkOverrideOnExpire = true;
            job.expireRequiresEnemiesNearby = true;
            job.collideWithPawns = true;
            return job;
        }

        internal static RaidPlan_Exterminate PlanOf(Pawn pawn)
        {
            return pawn.GetLord() is Lord lord ? pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_Exterminate : null;
        }
    }

    /// <summary>Attacks someone who's down. Vanilla raiders don't see them as a threat anymore, and leave them alone.</summary>
    public class JobGiver_FinishOff : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Thing victim = JobGiver_GoToTarget.PlanOf(pawn)?.Targets(pawn.Map)
                .Where(target => target is Pawn { Downed: true })
                .OrderBy(target => target.Position.DistanceToSquared(pawn.Position))
                .FirstOrDefault(target => pawn.CanReach(target, PathEndMode.Touch, Danger.Deadly));
            if (victim == null)
            {
                return null;
            }
            Job job = JobMaker.MakeJob(JobDefOf.AttackMelee, victim);
            job.killIncappedTarget = true;
            job.expiryInterval = 200;
            job.checkOverrideOnExpire = true;
            return job;
        }
    }
}
