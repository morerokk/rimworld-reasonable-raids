using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.DumpWaste
{
    /// <summary>Everyone brings their waste to the spot that the plan picked, and then waits for the others.</summary>
    public class LordToil_DumpWaste : LordToil
    {
        private readonly RaidPlan_DumpWaste plan;
        private readonly bool inPeace;

        public LordToil_DumpWaste(RaidPlan_DumpWaste plan, bool inPeace)
        {
            this.plan = plan;
            this.inPeace = inPeace;
        }

        public override bool ForceHighStoryDanger => !inPeace;
        public override bool AllowSatisfyLongNeeds => false;

        public override void UpdateAllDuties()
        {
            foreach (Pawn pawn in lord.ownedPawns)
            {
                pawn.mindState.duty = new PawnDuty(inPeace ? DumpWasteDefOf.RR_DumpInPeace : DumpWasteDefOf.RR_DumpWaste, plan.spot.IsValid ? plan.spot : pawn.PositionHeld);
            }
        }
    }

    public class JobGiver_DumpWaste : ThinkNode_JobGiver
    {
        private const int SpotRadius = 5;

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!(pawn.GetLord() is Lord lord)
                || !(pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) is RaidPlan_DumpWaste plan)
                || !plan.spot.IsValid
                || !RaidPlan_DumpWaste.PacksOf(pawn).Any()
                || !CarryUtility.CanCarryOff(pawn)
                || !CellFinder.TryFindRandomReachableNearbyCell(plan.spot, pawn.Map, SpotRadius, TraverseParms.For(pawn), cell => cell.Standable(pawn.Map) && pawn.CanReserveAndReach(cell, PathEndMode.OnCell, Danger.Deadly), null, out IntVec3 dumpCell))
            {
                return null;
            }
            return JobMaker.MakeJob(DumpWasteDefOf.RR_DumpWastepacks, dumpCell);
        }
    }
}
