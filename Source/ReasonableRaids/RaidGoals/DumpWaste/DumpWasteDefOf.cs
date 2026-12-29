using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.DumpWaste
{
    [DefOf]
    public static class DumpWasteDefOf
    {
        public static DutyDef RR_DumpInPeace;
        public static DutyDef RR_DumpWaste;
        public static JobDef RR_DumpWastepacks;

        static DumpWasteDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DumpWasteDefOf));
        }
    }
}
