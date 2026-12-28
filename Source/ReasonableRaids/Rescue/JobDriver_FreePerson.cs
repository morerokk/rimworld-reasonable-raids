using System.Collections.Generic;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Rescue
{
    public class JobDriver_FreePerson : JobDriver
    {
        private const int FreeingTicks = 120;

        private Pawn Person => (Pawn)TargetThingA;

        private RaidPlan_Rescue Plan => pawn.Map.GetComponent<RaidPlanTracker>().PlanFor(pawn.GetLord()) as RaidPlan_Rescue;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Person, job, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Plan == null || !Plan.Worker.IsTarget(Person, pawn.Faction));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.WaitWith(TargetIndex.A, FreeingTicks, useProgressBar: true);
            yield return Toils_General.Do(() => Plan.Free(Person, pawn.GetLord()));
        }
    }
}
