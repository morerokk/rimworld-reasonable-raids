using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Escape
{
    /// <summary>Goes to the shuttle to leave with it, and only breaks through walls if there's no other way.</summary>
    public class JobGiver_BoardShuttle : ThinkNode_JobGiver
    {
        private const int CheckOverrideInterval = 500;

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (EscapeUtility.ShuttleFor(pawn) is Building_RaiderShuttle shuttle && pawn.CanReach(shuttle, PathEndMode.Touch, Danger.Deadly))
            {
                Job job = JobMaker.MakeJob(EscapeDefOf.RR_BoardShuttle, shuttle);
                job.locomotionUrgency = LocomotionUrgency.Jog;
                return job;
            }
            if (!EscapeUtility.TryFindExit(pawn, out IntVec3 exit, TraverseMode.PassAllDestroyableThings))
            {
                return null;
            }
            // Also gets them there when the shuttle is still on its way
            return BreakThroughUtility.TryMakeBreakThroughJob(pawn, exit)
                ?? (pawn.Position == exit ? null : JobMaker.MakeJob(JobDefOf.Goto, exit, CheckOverrideInterval, checkOverrideOnExpiry: true));
        }
    }

    public class JobDriver_BoardShuttle : JobDriver
    {
        private Building_RaiderShuttle Shuttle => (Building_RaiderShuttle)TargetThingA;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // There's room for everyone
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(() => Shuttle.Board(pawn));
        }
    }
}
