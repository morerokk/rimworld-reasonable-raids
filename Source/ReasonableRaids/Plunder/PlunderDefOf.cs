using RimWorld;
using Verse.AI;

namespace Rokk.ReasonableRaids.Plunder
{
    [DefOf]
    public static class PlunderDefOf
    {
        public static DutyDef RR_Plunder;

        static PlunderDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(PlunderDefOf));
        }
    }
}
