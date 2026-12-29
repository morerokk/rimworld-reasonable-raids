using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    [DefOf]
    public static class AbductDefOf
    {
        public static DutyDef RR_Abduct;
        public static HediffDef RR_TiedUp;

        static AbductDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AbductDefOf));
        }
    }
}
