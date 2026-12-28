using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.Extort
{
    /// <summary>They think that you'd rather pay than fight. They demand a certain amount of one thing that you have plenty of.</summary>
    public class RaidGoalWorker_Extort : RaidGoalWorker
    {
        /// <summary>How much market value the raiders demand per raid point.</summary>
        public float valuePerPoint = 1f;

        /// <summary>The raiders never demand more than this part of what you have of something.</summary>
        public float maxStockFraction = 0.5f;

        /// <summary>The raiders don't bother demanding something that's worth less than this.</summary>
        public float minDemandValue = 300f;

        /// <summary>How much more likely the raiders are to demand silver than something else of the same value.</summary>
        public float silverFactor = 3f;

        /// <summary>How long you have to pay, counted from the arrival of the raid.</summary>
        public IntRange ticksToPay = new IntRange(15000, 25000);

        public override float SelectionWeight(IncidentParms parms)
        {
            float weight = base.SelectionWeight(parms);
            return weight > 0f && PossibleDemands(parms).Any() ? weight : 0f;
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            if (!PossibleDemands(parms).TryRandomElementByWeight(demand => demand.Count * demand.ThingDef.BaseMarketValue * (demand.ThingDef == ThingDefOf.Silver ? silverFactor : 1f), out ThingDefCount chosen))
            {
                return null;
            }
            int timeToPay = ticksToPay.RandomInRange;
            return new RaidPlan_Extort
            {
                goal = def,
                faction = parms.faction,
                demandedDef = chosen.ThingDef,
                demandedCount = chosen.Count,
                timeToPay = timeToPay,
                deadlineTick = Find.TickManager.TicksGame + timeToPay
            };
        }

        private List<ThingDefCount> PossibleDemands(IncidentParms parms)
        {
            return ((Map)parms.target).listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
                .Where(thing => CanBeDemanded(thing.def) && NegotiationUtility.IsInStockpile(thing))
                .GroupBy(thing => thing.def, thing => thing.stackCount)
                .Select(stacks => new ThingDefCount(stacks.Key, CountToDemand(stacks.Key, stacks.Sum(), parms.points)))
                .Where(demand => demand.Count * demand.ThingDef.BaseMarketValue >= minDemandValue)
                .ToList();
        }

        private static bool CanBeDemanded(ThingDef thingDef)
        {
            // Food is what starving raiders are after. Things that don't stack often come in different qualities and materials.
            return thingDef.stackLimit > 1
                && !thingDef.MadeFromStuff
                && !thingDef.HasComp(typeof(CompQuality))
                && !thingDef.IsNutritionGivingIngestible
                && TradeUtility.EverPlayerSellable(thingDef);
        }

        private int CountToDemand(ThingDef thingDef, int stock, float points)
        {
            return Mathf.FloorToInt(Mathf.Min(points * valuePerPoint / thingDef.BaseMarketValue, stock * maxStockFraction));
        }
    }
}
