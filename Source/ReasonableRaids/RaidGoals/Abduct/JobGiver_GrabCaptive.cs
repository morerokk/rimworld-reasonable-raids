using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>Like vanilla's JobGiver_Kidnap, but looks further, because this is what the raiders came for.</summary>
    public class JobGiver_GrabCaptive : ThinkNode_JobGiver
    {
        private const float SearchRadius = 40f;

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!CarryUtility.CanCarryOff(pawn)
                || GenAI.InDangerousCombat(pawn)
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(pawn.GetLord()) is RaidPlan_Abduct plan)
                || !plan.NeedsMoreGrabbers(pawn.Map)
                || !CaptiveUtility.TryFindVictim(pawn, SearchRadius, out Pawn victim)
                || !EscapeUtility.TryFindExit(pawn, out IntVec3 exit))
            {
                return null;
            }
            return CaptiveUtility.MakeCarryOffJob(pawn, victim, exit);
        }
    }
}
