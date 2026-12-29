using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>Keeps a captive from getting up in the arms of a raider. Ends by itself once the raider no longer has them.</summary>
    public class Hediff_TiedUp : Hediff
    {
        public override bool ShouldRemove => !(pawn.ParentHolder is Pawn_CarryTracker carrier) || carrier.pawn.Faction == Faction.OfPlayer;
    }
}
