using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>
    /// Holds off anyone who comes near the raider that the duty's focus is on. Vanilla's bodyguards use the same distance for
    /// fighting as for following, which would keep these from shooting back at anyone with a decent gun.
    /// </summary>
    public class JobGiver_CoverCarrier : JobGiver_AIDefendPawn
    {
        // Enemies this close to the carrier are a threat
        private const float CoverRadius = 40f;

        // Raiders who are further away than this catch up first
        private const float MaxDistanceFromCarrier = 25f;

        // The carrier keeps moving, so they can't stay in one place for as long as in a normal fight
        private const int MaxFightTicks = 120;

        protected override Pawn GetDefendee(Pawn pawn)
        {
            return pawn.mindState.duty.focus.Pawn;
        }

        protected override float GetFlagRadius(Pawn pawn)
        {
            return CoverRadius;
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            // Giddy-Up changes the focus for the mounts of raiders
            if (!(GetDefendee(pawn) is Pawn carrier) || !pawn.Position.InHorDistOf(carrier.PositionHeld, MaxDistanceFromCarrier))
            {
                return null;
            }
            Job job = base.TryGiveJob(pawn);
            if (job != null && job.expiryInterval > MaxFightTicks)
            {
                job.expiryInterval = MaxFightTicks;
            }
            return job;
        }
    }
}
