using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Smash
{
    /// <summary>
    /// They want to destroy something, and don't care about taking anything. Subclasses decide what offends them.
    /// Amounts are in pieces, but some pieces can count for more than one.
    /// </summary>
    public abstract class RaidGoalWorker_Smash : RaidGoalWorker_Targeted
    {
        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            // Not everything that can be smashed can also be moved
            return map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).Concat(map.listerBuildings.allBuildingsColonist);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Smash { pieces = AllPieces(map, raiders) };
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            return Mathf.Max(1f, Mathf.Ceil(base.WantedAmount(points, colonyAmount)));
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToString("F0");
        }

        /// <summary>Everything that counts once it's destroyed. Usually the same as the targets.</summary>
        public virtual List<Thing> AllPieces(Map map, Faction raiders)
        {
            return AllTargets(map, raiders);
        }

        /// <summary>Finds the nearest target at the spot that this raider can get to without having to break through anything.</summary>
        public bool TryFindTargetFor(Pawn pawn, IntVec3 spot, out Thing target)
        {
            return GenRadial.RadialDistinctThingsAround(spot, pawn.Map, SpotRadius, useCenter: true)
                .Where(thing => IsTarget(thing, pawn.Faction) && pawn.CanReach(thing, PathEndMode.Touch, Danger.Deadly, mode: TraverseMode.NoPassClosedDoors))
                .TryMinBy(thing => thing.Position.DistanceToSquared(pawn.Position), out target);
        }
    }
}
