using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    /// <summary>
    /// Goes to the spot that the plan picked, and breaks through walls and doors if there's no open route.
    /// Does the same as vanilla's JobGiver_AISapper, but mods that improve raids tend to make that one go after colonists instead.
    /// </summary>
    public class JobGiver_GoToSpot : ThinkNode_JobGiver
    {
        private const float CloseEnough = 10f;
        private const int CheckOverrideInterval = 500;

        protected override Job TryGiveJob(Pawn pawn)
        {
            IntVec3 spot = pawn.mindState.duty.focus.Cell;
            if (!spot.IsValid
                || HasArrived(pawn, spot)
                || !pawn.CanReach(spot, PathEndMode.OnCell, Danger.Deadly, mode: TraverseMode.PassAllDestroyableThings))
            {
                return null;
            }
            return BreakThroughUtility.TryMakeBreakThroughJob(pawn, spot)
                ?? JobMaker.MakeJob(JobDefOf.Goto, spot, CheckOverrideInterval, checkOverrideOnExpiry: true);
        }

        private static bool HasArrived(Pawn pawn, IntVec3 spot)
        {
            return pawn.Position.InHorDistOf(spot, CloseEnough)
                && spot.GetRoom(pawn.Map) == pawn.GetRoom()
                && spot.WithinRegions(pawn.Position, pawn.Map, 9, TraverseMode.NoPassClosedDoors);
        }
    }
}
