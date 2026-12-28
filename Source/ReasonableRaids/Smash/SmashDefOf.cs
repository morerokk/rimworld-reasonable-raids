using RimWorld;
using Verse.AI;

namespace Rokk.ReasonableRaids.Smash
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
