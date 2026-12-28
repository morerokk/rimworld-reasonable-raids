using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Negotiation
{
    /// <summary>
    /// Like vanilla's staging, but the raiders don't attack anyone who comes close, and nobody sees them as a threat yet.
    /// </summary>
    public class LordToil_PrepareInPeace : LordToil_Stage
    {
        public LordToil_PrepareInPeace(IntVec3 stagingPoint) : base(stagingPoint)
        {
        }

        public override bool ForceHighStoryDanger => false;

        public override void UpdateAllDuties()
        {
            foreach (Pawn pawn in lord.ownedPawns)
            {
                pawn.mindState.duty = new PawnDuty(NegotiationDefOf.RR_PrepareInPeace, FlagLoc);
            }
        }
    }
}
