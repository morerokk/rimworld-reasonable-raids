using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    /// <summary>
    /// Raiders who landed in drop pods can be inside a closed base. They can get to their targets, but not back out,
    /// so they break an exit first.
    /// </summary>
    public class JobGiver_BreakOut : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (EscapeUtility.CanWalkOut(pawn)
                || !pawn.CanReach(pawn.mindState.duty.focus.Cell, PathEndMode.OnCell, Danger.Deadly)
                || !EscapeUtility.TryFindExit(pawn, out IntVec3 exit, TraverseMode.PassAllDestroyableThings))
            {
                return null;
            }
            return BreakThroughUtility.TryMakeBreakThroughJob(pawn, exit);
        }
    }
}
