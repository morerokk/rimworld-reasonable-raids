using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse.AI;

namespace Rokk.ReasonableRaids.Exterminate
{
    [DefOf]
    public static class ExterminateDefOf
    {
        public static DutyDef RR_BreakDefence;
        public static DutyDef RR_HuntSurvivors;

        public static RaidGoalDef RR_SurvivorHunt;
        public static IncidentDef RR_SurvivorHuntRaid;

        static ExterminateDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ExterminateDefOf));
        }
    }
}
