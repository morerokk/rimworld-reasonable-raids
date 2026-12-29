using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Rescue
{
    [DefOf]
    public static class RescueDefOf
    {
        public static DutyDef RR_Rescue;
        public static JobDef RR_FreePerson;

        static RescueDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RescueDefOf));
        }
    }
}
