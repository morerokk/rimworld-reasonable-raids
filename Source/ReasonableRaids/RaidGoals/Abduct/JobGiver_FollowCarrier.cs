using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>
    /// Stays near the raider that the duty's focus is on. Unlike vanilla's version it accepts a focus that isn't a pawn, because
    /// Giddy-Up changes it for the mounts of raiders.
    /// </summary>
    public class JobGiver_FollowCarrier : JobGiver_AIFollowEscortee
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            return pawn.mindState.duty.focus.Pawn != null ? base.TryGiveJob(pawn) : null;
        }
    }
}
