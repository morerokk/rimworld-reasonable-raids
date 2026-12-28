using System.Linq;
using RimWorld;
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
            foreach (Pawn pawn in lord.ownedPawns.ToList())
            {
                pawn.mindState.duty = plan.MakeDutyFor(pawn);
                pawn.TryGetComp<CompCanBeDormant>()?.WakeUp();
            }
        }
    }

    /// <summary>The raid is over, and everyone goes straight home. Raiders who are carrying loot or a person keep it.</summary>
    public class LordToil_LeaveInOrder : LordToil
    {
        private readonly DutyDef leaveDuty;
        private readonly bool inPeace;

        /// <param name="inPeace">Whether the raiders and the colony leave each other alone. Turrets won't shoot at them either.</param>
        public LordToil_LeaveInOrder(bool inPeace = false)
        {
            this.inPeace = inPeace;
            leaveDuty = inPeace ? TargetedDefOf.RR_LeaveInPeace : DutyDefOf.ExitMapBest;
        }

        public static PawnDuty MakeLeaveDuty(DutyDef def)
        {
            return new PawnDuty(def) { locomotion = LocomotionUrgency.Jog, canDig = true };
        }

        public override bool AllowSatisfyLongNeeds => false;
        public override bool AllowSelfTend => false;

        public override void UpdateAllDuties()
        {
            // Someone who's already at the map edge leaves the map, and with that the lord, as soon as their job is interrupted
            foreach (Pawn pawn in lord.ownedPawns.ToList())
            {
                if (pawn.mindState.duty?.def == leaveDuty)
                {
                    continue;
                }
                pawn.mindState.duty = MakeLeaveDuty(leaveDuty);
                // Interrupting someone who's carrying loot or a person would make them drop it. Kidnapping isn't part of any
                // peaceful deal, so then they should.
                bool keepsCarrying = CarryUtility.IsCarryingSomethingOff(pawn) && !(inPeace && pawn.CurJobDef == JobDefOf.Kidnap);
                if (!keepsCarrying && pawn.jobs.curJob != null)
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
        }
    }
}
