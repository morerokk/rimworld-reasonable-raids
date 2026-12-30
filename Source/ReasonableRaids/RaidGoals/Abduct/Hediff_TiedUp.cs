using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>Keeps a captive from getting up. Ends by itself once their captor is stopped or leaves them behind.</summary>
    public class Hediff_TiedUp : Hediff
    {
        private const float MaxCaptorDistance = 10f;

        public Pawn captor;

        public override bool ShouldRemove => pawn.ParentHolder is Pawn_CarryTracker carrier
            ? carrier.pawn.Faction == Faction.OfPlayer
            : !IsCaptorNear();

        private bool IsCaptorNear()
        {
            return captor != null
                && captor.Spawned
                && !captor.Downed
                && pawn.Spawned
                && captor.Map == pawn.Map
                && captor.Position.InHorDistOf(pawn.Position, MaxCaptorDistance);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref captor, "captor");
        }
    }
}
