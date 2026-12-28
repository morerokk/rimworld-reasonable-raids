using System;
using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Negotiation
{
    public static class NegotiationUtility
    {
        /// <summary>Whether this raider is waiting for an answer, or leaving because they got what they wanted.</summary>
        public static bool IsInPeace(Pawn raider)
        {
            DutyDef duty = raider.mindState?.duty?.def;
            return duty != null && (duty == NegotiationDefOf.RR_PrepareInPeace || duty == TargetedDefOf.RR_LeaveInPeace);
        }

        /// <summary>The plan of this raider's raid, if they're willing to talk about payment. That's only while they're waiting in peace.</summary>
        public static RaidPlan PayablePlanOf(Pawn raider)
        {
            return raider != null && raider.Spawned && !raider.Downed && raider.RaceProps.Humanlike
                && raider.GetLord() is Lord lord
                && lord.CurLordToil is LordToil_PrepareInPeace
                && lord.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) is RaidPlan plan
                && plan.goal.CanBePaidOff
                && plan.outcome == RaidOutcome.InProgress
                && !plan.truceOver
                ? plan
                : null;
        }

        /// <summary>Like with trading, only things in storage or in the home area can be handed over.</summary>
        public static bool IsInStockpile(Thing thing)
        {
            return thing.def.category == ThingCategory.Item
                && !thing.Position.Fogged(thing.Map)
                && (thing.IsInAnyStorage() || thing.Map.areaManager.Home[thing.Position]);
        }

        /// <summary>Picks from these things, in this order, until there's enough.</summary>
        /// <param name="things">Things on the negotiator's map. The ones that aren't in a stockpile or can't be reached are skipped.</param>
        /// <param name="amountOf">How much a whole stack is worth to the raiders, in the same measure as the amount.</param>
        public static bool TryPickFromStockpiles(Pawn negotiator, IEnumerable<Thing> things, Func<Thing, float> amountOf, float amount, out List<ThingCount> offer)
        {
            offer = new List<ThingCount>();
            foreach (Thing thing in things)
            {
                if (!IsInStockpile(thing) || !negotiator.Map.reachability.CanReach(negotiator.Position, thing, PathEndMode.Touch, TraverseMode.PassDoors, Danger.Some))
                {
                    continue;
                }
                float amountPerUnit = amountOf(thing) / thing.stackCount;
                int count = Mathf.Min(thing.stackCount, Mathf.CeilToInt(amount / amountPerUnit));
                offer.Add(new ThingCount(thing, count));
                amount -= count * amountPerUnit;
                if (amount <= 0.001f)
                {
                    return true;
                }
            }
            return false;
        }

        public static void PayOff(RaidPlan plan, List<ThingCount> payment)
        {
            foreach (ThingCount thingCount in payment)
            {
                thingCount.Thing.SplitOff(thingCount.Count).Destroy();
            }
            plan.outcome = RaidOutcome.PaidOff;
        }
    }
}
