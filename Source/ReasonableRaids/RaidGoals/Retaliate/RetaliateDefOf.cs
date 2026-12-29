using RimWorld;

namespace Rokk.ReasonableRaids.RaidGoals.Retaliate
{
    [DefOf]
    public static class RetaliateDefOf
    {
        public static GrievanceDef RR_DestroyedSettlement;
        public static GrievanceDef RR_RaidedWorksite;

        static RetaliateDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RetaliateDefOf));
        }
    }
}
