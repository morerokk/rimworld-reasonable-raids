using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Plunder
{
    /// <summary>
    /// They want to take something from you, and would rather not fight for it. Subclasses decide what counts as loot
    /// and how it's measured. All amounts below use that measure.
    /// </summary>
    public abstract class RaidGoalWorker_Plunder : RaidGoalWorker
    {
        /// <summary>Loot this close together counts as one stash.</summary>
        public const float StashRadius = 12f;

        // Every stash is centered on a good stack, so checking the best ones is enough
        private const int MaxStashCandidates = 40;

        /// <summary>How much the raiders want per raid point.</summary>
        public float amountPerPoint;

        /// <summary>The raiders never want more than this part of the colony's loot.</summary>
        public float maxLootFraction = 0.3f;

        /// <summary>A colony with less loot than this isn't worth plundering.</summary>
        public float minColonyLoot;

        /// <summary>The raiders don't bother with stacks smaller than this.</summary>
        public float minStackAmount;

        /// <summary>The raiders leave once this part of the whole raid is dead, downed or captured.</summary>
        public FloatRange lossesBeforeLeaving = new FloatRange(0.25f, 0.35f);

        /// <summary>How long the raiders keep trying, counted from the moment they move in.</summary>
        public IntRange ticksBeforeGivingUp = new IntRange(20000, 27500);

        public abstract float AmountOf(Thing thing);

        public abstract string FormatAmount(float amount);

        protected abstract bool IsWantedKind(Thing thing);

        public bool IsLoot(Thing thing)
        {
            return thing.def.stealable
                && !(thing is Corpse)
                && (thing.Faction == null || thing.Faction == Faction.OfPlayer)
                && !thing.Position.Fogged(thing.Map)
                && IsWantedKind(thing)
                && AmountOf(thing) >= minStackAmount;
        }

        public override float SelectionWeight(IncidentParms parms)
        {
            return AllLoot((Map)parms.target).Sum(AmountOf) >= minColonyLoot ? base.SelectionWeight(parms) : 0f;
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            // Nobody knows yet where the raiders will arrive, so they check whether they can reach the stash once they're there
            if (!TryFindBestStash(map, _ => true, out IntVec3 stash))
            {
                return null;
            }
            return new RaidPlan_Plunder
            {
                goal = def,
                faction = parms.faction,
                stash = stash,
                wanted = Mathf.Max(minStackAmount, Mathf.Min(parms.points * amountPerPoint, AllLoot(map).Sum(AmountOf) * maxLootFraction)),
                maxLosses = lossesBeforeLeaving.RandomInRange,
                patienceTicks = ticksBeforeGivingUp.RandomInRange
            };
        }

        public bool AnyLootNear(IntVec3 stash, Map map)
        {
            return GenRadial.RadialDistinctThingsAround(stash, map, StashRadius, useCenter: true).Any(IsLoot);
        }

        /// <summary>Finds a place to stand in the middle of the best pile of loot.</summary>
        public bool TryFindBestStash(Map map, Predicate<IntVec3> canReach, out IntVec3 stash)
        {
            stash = IntVec3.Invalid;
            List<Thing> loot = AllLoot(map);
            IEnumerable<Thing> centers = loot
                .OrderByDescending(AmountOf)
                .Take(MaxStashCandidates)
                .OrderByDescending(center => loot.Where(thing => thing.Position.InHorDistOf(center.Position, StashRadius)).Sum(AmountOf));
            foreach (Thing center in centers)
            {
                // Some furniture can't be walked over. Raiders sent to its own cell would smash it to get there.
                if (TryFindCellToStand(center, out IntVec3 cell) && canReach(cell))
                {
                    stash = cell;
                    return true;
                }
            }
            return false;
        }

        private static bool TryFindCellToStand(Thing thing, out IntVec3 result)
        {
            Map map = thing.Map;
            Room room = thing.GetRoom();
            // Things that block movement have no room of their own. If those are against an outer wall, the inside is the right side.
            result = thing.OccupiedRect().Concat(GenAdj.CellsAdjacent8Way(thing))
                .Where(cell => cell.InBounds(map) && cell.Standable(map) && (room == null || cell.GetRoom(map) == room))
                .OrderBy(cell => cell.GetRoom(map)?.TouchesMapEdge ?? true)
                .FirstOrFallback(IntVec3.Invalid);
            return result.IsValid;
        }

        /// <summary>Finds the best loot that this raider can carry off without having to break through anything.</summary>
        public bool TryFindLootFor(Pawn pawn, out Thing loot)
        {
            Predicate<Thing> validator = thing => IsLoot(thing) && !thing.IsBurning() && pawn.CanReserve(thing);
            loot = GenClosest.ClosestThing_Regionwise_ReachablePrioritized(
                pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.HaulableEverOrMinifiable), PathEndMode.ClosestTouch,
                TraverseParms.For(TraverseMode.NoPassClosedDoors, Danger.Some), StashRadius * 2f, validator, AmountOf, 30, 30);
            return loot != null;
        }

        /// <summary>How much this raider is carrying off, or 0 if they aren't stealing anything.</summary>
        public float CarriedAmount(Pawn pawn)
        {
            return IsCarryingLoot(pawn) ? AmountOf(pawn.carryTracker.CarriedThing) : 0f;
        }

        public static bool IsCarryingLoot(Pawn pawn)
        {
            return pawn.CurJobDef == JobDefOf.Steal && pawn.carryTracker?.CarriedThing != null;
        }

        private List<Thing> AllLoot(Map map)
        {
            return map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEverOrMinifiable).Where(IsLoot).ToList();
        }
    }
}
