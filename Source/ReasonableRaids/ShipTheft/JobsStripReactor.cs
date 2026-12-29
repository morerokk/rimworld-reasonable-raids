using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.ShipTheft
{
    /// <summary>One raider at a time works on the reactor. The others stay on guard.</summary>
    public class JobGiver_StripReactor : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!CarryUtility.CanCarryOff(pawn)
                || GenAI.InDangerousCombat(pawn)
                || !(PlanOf(pawn) is RaidPlan_ShipTheft plan)
                || !(plan.Worker.AllTargets(pawn.Map, pawn.Faction)
                    .Where(reactor => pawn.CanReserve(reactor) && pawn.CanReach(reactor, PathEndMode.Touch, Danger.Deadly, mode: TraverseMode.NoPassClosedDoors))
                    .OrderBy(reactor => reactor.Position.DistanceToSquared(pawn.Position))
                    .FirstOrDefault() is Thing closest))
            {
                return null;
            }
            return JobMaker.MakeJob(ShipTheftDefOf.RR_StripReactorParts, closest);
        }

        internal static RaidPlan_ShipTheft PlanOf(Pawn pawn)
        {
            return pawn.GetLord() is Lord lord ? pawn.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_ShipTheft : null;
        }
    }

    public class JobDriver_StripReactorParts : JobDriver
    {
        private Building Reactor => (Building)TargetThingA;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Reactor, job, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !ShipTheftUtility.IsStartingReactor(Reactor) || JobGiver_StripReactor.PlanOf(pawn) == null);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil strip = ToilMaker.MakeToil("StripReactor");
            strip.tickIntervalAction = delta =>
            {
                pawn.rotationTracker.FaceTarget(Reactor);
                RaidPlan_ShipTheft plan = JobGiver_StripReactor.PlanOf(pawn);
                plan.ticksStripped += delta;
                if (plan.ticksStripped >= plan.Worker.ticksToStrip)
                {
                    plan.FinishStripping(pawn, Reactor);
                    ReadyForNextToil();
                }
            };
            strip.defaultCompleteMode = ToilCompleteMode.Never;
            strip.WithProgressBar(TargetIndex.A, () => JobGiver_StripReactor.PlanOf(pawn) is RaidPlan_ShipTheft plan ? plan.ticksStripped / plan.Worker.ticksToStrip : 0f);
            strip.WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
            yield return strip;
        }
    }
}
