using System.Collections.Generic;
using Rokk.ReasonableRaids.RaidGoals.Abduct;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Turncoat
{
    /// <summary>Ties up someone who's down and stops their bleeding, so they survive being carried off.</summary>
    public class JobDriver_PatchUpCaptive : JobDriver
    {
        private const int PatchUpTicks = 400;

        private Pawn Captive => (Pawn)TargetThingA;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Captive, job, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !Captive.Downed);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
            yield return Toils_General.WaitWith(TargetIndex.A, PatchUpTicks, useProgressBar: true, maintainPosture: true);
            yield return Toils_General.Do(() => RaidPlan_Abduct.PatchUp(Captive));
        }
    }
}
