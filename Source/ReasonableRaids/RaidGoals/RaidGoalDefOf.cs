using RimWorld;

namespace Rokk.ReasonableRaids.RaidGoals
{
    [DefOf]
    public static class RaidGoalDefOf
    {
        public static RaidGoalDef RR_Intimidation;
        public static RaidGoalDef RR_Retaliation;

        static RaidGoalDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RaidGoalDefOf));
        }
    }
}
