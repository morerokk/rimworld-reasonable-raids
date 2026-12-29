using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    [DefOf]
    public static class ShipTheftDefOf
    {
        public static DutyDef RR_StripReactor;
        public static JobDef RR_StripReactorParts;
        public static JobDef RR_ReplaceReactorParts;

        static ShipTheftDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ShipTheftDefOf));
        }
    }
}
