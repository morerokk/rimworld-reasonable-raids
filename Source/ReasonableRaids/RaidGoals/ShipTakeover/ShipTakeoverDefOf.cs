using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTakeover
{
    [DefOf]
    public static class ShipTakeoverDefOf
    {
        public static RaidGoalDef RR_ShipTakeover;
        public static DutyDef RR_SeizeShip;
        public static DutyDef RR_HoldShip;
        public static DutyDef RR_BoardShip;
        public static JobDef RR_EnterStolenShip;

        static ShipTakeoverDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ShipTakeoverDefOf));
        }
    }
}
