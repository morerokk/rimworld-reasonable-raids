using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Negotiation
{
    [DefOf]
    public static class NegotiationDefOf
    {
        public static DutyDef RR_PrepareInPeace;
        public static JobDef RR_OfferPayment;

        static NegotiationDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(NegotiationDefOf));
        }
    }
}
