using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Escape
{
    [DefOf]
    public static class EscapeDefOf
    {
        public static DutyDef RR_LeaveByShuttle;
        public static JobDef RR_BoardShuttle;
        [MayRequireOdyssey]
        public static ThingDef RR_RaiderShuttle;
        [MayRequireOdyssey]
        public static ThingDef RR_RaiderShuttleIncoming;
        [MayRequireOdyssey]
        public static ThingDef RR_RaiderShuttleLeaving;

        static EscapeDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(EscapeDefOf));
        }
    }
}
