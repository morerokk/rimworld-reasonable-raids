using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    /// <summary>
    /// The raiders are after certain things on the map. They go to the spot with the most of them, and move on to the next
    /// spot when they're done there. Subclasses decide what the targets are and how they're measured. All amounts below
    /// use that measure.
    /// </summary>
    public abstract class RaidGoalWorker_Targeted : RaidGoalWorker
    {
        /// <summary>Targets this close together belong to the same spot.</summary>
        public const float SpotRadius = 12f;

        // Every spot is centered on a good target, so checking the best ones is enough
        private const int MaxSpotCandidates = 40;

        /// <summary>How much the raiders want per raid point.</summary>
        public float amountPerPoint;

        /// <summary>The raiders never want more than this part of what the colony has.</summary>
        public float maxColonyFraction = 0.3f;

        /// <summary>A colony that has less than this isn't worth raiding.</summary>
        public float minColonyAmount;

        /// <summary>The raiders leave once this part of the whole raid is dead, downed or captured.</summary>
        public FloatRange lossesBeforeLeaving = new FloatRange(0.25f, 0.35f);

        /// <summary>How long the raiders keep trying, counted from the moment they move in.</summary>
        public IntRange ticksBeforeGivingUp = new IntRange(20000, 27500);

        public abstract float AmountOf(Thing thing);

        public abstract string FormatAmount(float amount);

        public abstract bool IsTarget(Thing thing, Faction raiders);

        /// <summary>Things on the map that could be targets. <see cref="IsTarget"/> still has to be checked.</summary>
        protected abstract IEnumerable<Thing> CandidatesOn(Map map);

        protected abstract RaidPlan_Targeted NewPlan(Map map, Faction raiders);

        public List<Thing> AllTargets(Map map, Faction raiders)
        {
            return CandidatesOn(map).Where(thing => IsTarget(thing, raiders)).ToList();
        }

        public override float SelectionWeight(IncidentParms parms)
        {
            float weight = base.SelectionWeight(parms);
            return weight > 0f && AllTargets((Map)parms.target, parms.faction).Sum(AmountOf) >= minColonyAmount ? weight : 0f;
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            // Nobody knows yet where the raiders will arrive, so they check whether they can reach the spot once they're there
            if (!TryFindBestSpot(map, parms.faction, _ => true, out IntVec3 spot))
            {
                return null;
            }
            RaidPlan_Targeted plan = NewPlan(map, parms.faction);
            plan.goal = def;
            plan.faction = parms.faction;
            plan.spot = spot;
            plan.wanted = WantedAmount(parms.points, AllTargets(map, parms.faction).Sum(AmountOf));
            plan.maxLosses = lossesBeforeLeaving.RandomInRange;
            plan.patienceTicks = ticksBeforeGivingUp.RandomInRange;
            return plan;
        }

        protected virtual float WantedAmount(float points, float colonyAmount)
        {
            return Mathf.Min(points * amountPerPoint, colonyAmount * maxColonyFraction);
        }

        /// <summary>Whether there's still a target at this spot that doesn't take breaking into another room.</summary>
        public bool AnyTargetAt(IntVec3 spot, Map map, Faction raiders)
        {
            TraverseParms walking = TraverseParms.For(TraverseMode.NoPassClosedDoors);
            return GenRadial.RadialDistinctThingsAround(spot, map, SpotRadius, useCenter: true)
                .Any(thing => IsTarget(thing, raiders) && map.reachability.CanReach(spot, thing, PathEndMode.Touch, walking));
        }

        /// <summary>Finds a place to stand in the middle of the most targets.</summary>
        public bool TryFindBestSpot(Map map, Faction raiders, Predicate<IntVec3> canReach, out IntVec3 spot)
        {
            spot = IntVec3.Invalid;
            List<Thing> targets = AllTargets(map, raiders);
            IEnumerable<Thing> centers = targets
                .OrderByDescending(AmountOf)
                .Take(MaxSpotCandidates)
                .OrderByDescending(center => targets.Where(thing => thing.Position.InHorDistOf(center.Position, SpotRadius)).Sum(AmountOf));
            foreach (Thing center in centers)
            {
                // Some furniture can't be walked over. Raiders sent to its own cell would smash it to get there.
                if (TryFindCellToStand(center, out IntVec3 cell) && canReach(cell))
                {
                    spot = cell;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Finds a place to stand at this target.</summary>
        protected virtual bool TryFindCellToStand(Thing thing, out IntVec3 result)
        {
            Map map = thing.Map;
            Room room = thing.GetRoom();
            // Things that block movement have no room of their own. If those are against an outer wall, the inside is the right side.
            result = thing.OccupiedRect().Concat(GenAdj.CellsAdjacent8Way(thing))
                .Where(cell => cell.InBounds(map) && cell.Standable(map) && (room == null || cell.GetRoom(map) == room))
                .OrderBy(cell => !(cell.GetRoom(map) is Room side) || side.TouchesMapEdge || (map.Biome.inVacuum && side.PsychologicallyOutdoors))
                .FirstOrFallback(IntVec3.Invalid);
            return result.IsValid;
        }
    }
}
