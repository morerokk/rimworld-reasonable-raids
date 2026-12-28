using RimWorld;
using Rokk.ReasonableRaids.Smash;
using Verse.AI;

namespace Rokk.ReasonableRaids.Sabotage
{
    public class RaidPlan_Sabotage : RaidPlan_Smash
    {
        protected override DutyDef Duty => SabotageDefOf.RR_Sabotage;
    }

    [DefOf]
    public static class SabotageDefOf
    {
        public static DutyDef RR_Sabotage;

        static SabotageDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(SabotageDefOf));
        }
    }
}
