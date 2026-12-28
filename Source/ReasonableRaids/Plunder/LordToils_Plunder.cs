using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Plunder
{
    /// <summary>Everyone heads for the stash and grabs what they can. Whoever picks something up leaves with it right away.</summary>
    public class LordToil_Plunder : LordToil
    {
        private readonly RaidPlan_Plunder plan;

        public LordToil_Plunder(RaidPlan_Plunder plan)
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
                pawn.mindState.duty = new PawnDuty(PlunderDefOf.RR_Plunder, plan.stash);
                pawn.TryGetComp<CompCanBeDormant>()?.WakeUp();
            }
        }
    }

    /// <summary>The raid is over. Raiders who have loot keep it, and the others go straight home.</summary>
    public class LordToil_LeaveWithLoot : LordToil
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

    [DefOf]
    public static class PlunderDefOf
    {
        public static DutyDef RR_Plunder;

        static PlunderDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PlunderDefOf));
        }
    }
}
