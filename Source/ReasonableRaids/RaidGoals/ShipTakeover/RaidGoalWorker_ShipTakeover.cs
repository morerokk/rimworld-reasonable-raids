using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.ShipTheft;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTakeover
{
    /// <summary>
    /// They want your ship. They hold it until it's ready, and then fly off with it. Only happens if the player turned it on.
    /// </summary>
    public class RaidGoalWorker_ShipTakeover : RaidGoalWorker_Ship
    {
        /// <summary>How long you have to stop them after the first one is aboard.</summary>
        public int ticksToTakeoff = 2500;

        // The same amounts as vanilla sieges
        public FloatRange mealsPerRaider = new FloatRange(1f, 3f);
        /// <summary>How many meals are dropped at once, but always at least one for everyone who has none.</summary>
        public int mealsPerResupply = 12;

        /// <summary>No more raids come while there are already this many raiders at the ship.</summary>
        public int maxRaidersAtShip = 60;

        public override bool IsOnlyReasonFor(Map map)
        {
            return ShipTakeoverUtility.IsReasonForRaids(map);
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing is Building building
                && building.Spawned
                && building.Faction == Faction.OfPlayer
                && building.def == ThingDefOf.Ship_Reactor
                && building.GetComp<CompHibernatable>() is CompHibernatable hibernatable
                && hibernatable.State != HibernatableStateDefOf.Hibernating
                && ShipTakeoverUtility.HasAllParts(building);
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return map.listerThings.ThingsOfDef(ThingDefOf.Ship_Reactor);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_ShipTakeover();
        }
    }
}
