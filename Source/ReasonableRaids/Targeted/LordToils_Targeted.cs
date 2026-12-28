using RimWorld;
using Rokk.ReasonableRaids.Plunder;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Targeted
{
    /// <summary>Everyone heads for the spot that the plan picked, and does what the plan's duty says.</summary>
    public class LordToil_PursueTargets : LordToil
    {
        private readonly RaidPlan_Targeted plan;

        public LordToil_PursueTargets(RaidPlan_Targeted plan)
        {
            this.plan = plan;
        }

        public override bool ForceHighStoryDanger => true;
        public override bool AllowSatisfyLongNeeds => false;
        public override bool AllowSelfTend => false;

        public override void Init()
        {
            base.Init();
            plan.Notify_MovedIn();
        }

        public override void UpdateAllDuties()
        {
            foreach (Pawn pawn in lord.ownedPawns)
            {
                pawn.mindState.duty = new PawnDuty(plan.Duty, plan.spot);
                pawn.TryGetComp<CompCanBeDormant>()?.WakeUp();
            }
        }
    }

    /// <summary>The raid is over, and everyone goes straight home. Raiders who have loot keep it.</summary>
    public class LordToil_LeaveInOrder : LordToil
    {
        public override bool AllowSatisfyLongNeeds => false;
        public override bool AllowSelfTend => false;

        public override void UpdateAllDuties()
        {
            foreach (Pawn pawn in lord.ownedPawns)
            {
                if (pawn.mindState.duty?.def == DutyDefOf.ExitMapBest)
                {
                    continue;
                }
                pawn.mindState.duty = new PawnDuty(DutyDefOf.ExitMapBest) { locomotion = LocomotionUrgency.Jog, canDig = true };
                // Interrupting a thief would make them drop their loot
                if (!RaidGoalWorker_Plunder.IsCarryingLoot(pawn) && pawn.jobs.curJob != null)
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
        }
    }
}
