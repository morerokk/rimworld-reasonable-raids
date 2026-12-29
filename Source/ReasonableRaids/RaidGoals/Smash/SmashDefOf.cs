using RimWorld;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Smash
{
    [DefOf]
    public static class SmashDefOf
    {
        public static DutyDef RR_Smash;

        static SmashDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(SmashDefOf));
        }
    }
}
