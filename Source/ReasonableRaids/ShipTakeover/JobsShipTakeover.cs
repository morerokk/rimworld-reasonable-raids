using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.ShipTakeover
{
    public class JobGiver_EnterShip : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!pawn.RaceProps.Humanlike || GenAI.InDangerousCombat(pawn))
            {
                return null;
            }
            Building_CryptosleepCasket casket = CasketsFor(pawn)
                .Where(candidate => !candidate.HasAnyContents && pawn.CanReserveAndReach(candidate, PathEndMode.InteractionCell, Danger.Deadly))
                .OrderBy(candidate => candidate.Position.DistanceToSquared(pawn.Position))
                .FirstOrDefault();
            return casket != null ? JobMaker.MakeJob(ShipTakeoverDefOf.RR_EnterStolenShip, casket) : null;
        }

        internal static IEnumerable<Building_CryptosleepCasket> CasketsFor(Pawn raider)
        {
            Building ship = raider.GetLord() is Lord lord ? (raider.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_ShipTakeover)?.FindShip(raider.Map) : null;
            return ship != null ? ShipTakeoverUtility.CasketsOf(ship) : Enumerable.Empty<Building_CryptosleepCasket>();
        }
    }

    /// <summary>Throws out colonists and raiders from other factions who are in the ship.</summary>
    public class JobGiver_ClearShip : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!pawn.RaceProps.Humanlike || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || GenAI.InDangerousCombat(pawn))
            {
                return null;
            }
            Building_CryptosleepCasket casket = JobGiver_EnterShip.CasketsFor(pawn)
                .Where(candidate => candidate.ContainedThing is Pawn sleeper
                    && sleeper.Faction != null
                    && sleeper.Faction.HostileTo(pawn.Faction)
                    && pawn.CanReserveAndReach(candidate, PathEndMode.InteractionCell, Danger.Deadly))
                .OrderBy(candidate => candidate.Position.DistanceToSquared(pawn.Position))
                .FirstOrDefault();
            return casket != null ? ShipTakeoverUtility.MakeOpenJob(casket) : null;
        }
    }

    public class JobDriver_EnterStolenShip : JobDriver
    {
        private const int EnterTicks = 500;

        private Building_CryptosleepCasket Casket => (Building_CryptosleepCasket)TargetThingA;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Casket, job, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Casket.HasAnyContents);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
            yield return Toils_General.Wait(EnterTicks, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(Enter);
        }

        private void Enter()
        {
            // Despawning ends this job, so everything that's still needed has to be remembered
            Pawn raider = pawn;
            Building_CryptosleepCasket casket = Casket;
            Map map = Map;
            Lord lord = raider.GetLord();
            Building ship = (map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_ShipTakeover)?.FindShip(map);
            if (ship == null)
            {
                return;
            }
            raider.DeSpawnOrDeselect();
            casket.TryAcceptThing(raider);
            // They don't fight anymore, but weren't lost either
            lord.Notify_PawnLost(raider, PawnLostCondition.LeftVoluntarily);
            map.GetComponent<ShipTakeoverTracker>().Notify_RaiderAboard(ship, raider);
        }
    }
}
