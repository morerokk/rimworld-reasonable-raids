using RimWorld;
using Verse.AI;

namespace Rokk.ReasonableRaids.Abduct
{
    [DefOf]
    public static class AbductDefOf
    {
        public static DutyDef RR_Abduct;

        static AbductDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AbductDefOf));
        }
    }
}
