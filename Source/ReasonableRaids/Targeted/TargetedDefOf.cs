using RimWorld;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    [DefOf]
    public static class TargetedDefOf
    {
        public static DutyDef RR_LeaveInPeace;

        static TargetedDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TargetedDefOf));
        }
    }
}
