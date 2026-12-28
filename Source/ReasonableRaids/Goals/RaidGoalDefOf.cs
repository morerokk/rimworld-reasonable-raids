using RimWorld;

namespace Rokk.ReasonableRaids.Goals
{
    [DefOf]
    public static class RaidGoalDefOf
    {
        public static RaidGoalDef RR_Intimidation;

        static RaidGoalDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RaidGoalDefOf));
        }
    }
}
