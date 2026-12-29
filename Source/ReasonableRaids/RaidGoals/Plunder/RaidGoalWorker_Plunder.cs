using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Plunder
{
    /// <summary>
    /// They want to take something from you, and would rather not fight for it. Subclasses decide what counts as loot
    /// and how it's measured.
    /// </summary>
    public abstract class RaidGoalWorker_Plunder : RaidGoalWorker_Targeted
    {
        /// <summary>The raiders don't bother with stacks smaller than this.</summary>
        public float minStackAmount;

        protected abstract bool IsWantedKind(Thing thing);

        /// <summary>Whether this kind of loot is of any use to these raiders.</summary>
        public virtual bool IsUsefulTo(List<Pawn> raiders)
        {
            return true;
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing.def.stealable
                && !(thing is Corpse)
                && (thing.Faction == null || thing.Faction == Faction.OfPlayer)
                && !thing.Position.Fogged(thing.Map)
                && IsWantedKind(thing)
                && AmountOf(thing) >= minStackAmount;
        }

        /// <summary>Picks things from the colony's stockpiles that make up this amount, cheapest first.</summary>
        public bool TryMakeOffer(Pawn negotiator, float amount, out List<ThingCount> offer)
        {
            IEnumerable<Thing> cheapestFirst = CandidatesOn(negotiator.Map)
                .Where(IsWantedKind)
                .OrderBy(thing => thing.MarketValue * thing.stackCount / AmountOf(thing));
            return NegotiationUtility.TryPickFromStockpiles(negotiator, cheapestFirst, AmountOf, amount, out offer);
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEverOrMinifiable);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Plunder();
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            return Mathf.Max(minStackAmount, base.WantedAmount(points, colonyAmount));
        }

        /// <summary>Finds the best loot that this raider can carry off without having to break through anything.</summary>
        public bool TryFindLootFor(Pawn pawn, out Thing loot)
        {
            Predicate<Thing> validator = thing => IsTarget(thing, pawn.Faction) && !thing.IsBurning() && pawn.CanReserve(thing);
            loot = GenClosest.ClosestThing_Regionwise_ReachablePrioritized(
                pawn.Position, pawn.Map, ThingRequest.ForGroup(ThingRequestGroup.HaulableEverOrMinifiable), PathEndMode.ClosestTouch,
                TraverseParms.For(TraverseMode.NoPassClosedDoors, Danger.Some), SpotRadius * 2f, validator, AmountOf, 30, 30);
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
    }
}
