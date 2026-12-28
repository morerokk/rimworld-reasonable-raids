using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.Targeted
{
    public static class CarryUtility
    {
        /// <summary>Whether this raider could carry something off the map. Animals can't, for example.</summary>
        public static bool CanCarryOff(Pawn pawn)
        {
            return pawn.RaceProps.Humanlike && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
        }

        public static bool IsCarryingSomethingOff(Pawn pawn)
        {
            return pawn.carryTracker?.CarriedThing != null
                && (pawn.CurJobDef == JobDefOf.Steal || pawn.CurJobDef == JobDefOf.Kidnap || pawn.CurJobDef == JobDefOf.CarryDownedPawnToExit);
        }
    }
}
