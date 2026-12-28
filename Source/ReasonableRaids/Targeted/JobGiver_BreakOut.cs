using RimWorld;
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
