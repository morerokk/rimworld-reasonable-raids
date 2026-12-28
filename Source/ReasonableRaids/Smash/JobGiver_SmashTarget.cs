using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Smash
{
    public class JobGiver_SmashTarget : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Smash plan)
                || !plan.Worker.TryFindTargetFor(pawn, pawn.mindState.duty.focus.Cell, out Thing target))
            {
                return null;
            }
            // Vanilla decides how: with their weapon, by hand or by setting it on fire
            return TrashUtility.TrashJob(pawn, target, allowPunchingInert: true);
        }
    }
}
