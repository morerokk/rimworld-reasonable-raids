using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Exterminate
{
    /// <summary>Like vanilla's assault, but everyone goes after the plan's victims instead of random buildings.</summary>
    public class LordToil_Exterminate : LordToil_AssaultColony
    {
        private readonly DutyDef duty;

        public LordToil_Exterminate(DutyDef duty)
        {
            this.duty = duty;
        }

        public override void UpdateAllDuties()
        {
            foreach (Pawn pawn in lord.ownedPawns)
            {
                if (pawn.mindState != null && pawn.mindState.duty?.def != duty)
                {
                    pawn.mindState.duty = new PawnDuty(duty);
                    pawn.TryGetComp<CompCanBeDormant>()?.WakeUp();
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
        }
    }
}
