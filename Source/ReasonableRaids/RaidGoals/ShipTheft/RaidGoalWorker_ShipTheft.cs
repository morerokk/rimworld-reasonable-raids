using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.ShipTakeover;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    /// <summary>
    /// They want to get off the planet, and your reactor has the parts they're missing. Only one reactor is stripped per raid,
    /// so the amount is always 1.
    /// </summary>
    public class RaidGoalWorker_ShipTheft : RaidGoalWorker_Ship
    {
        /// <summary>What they take out of the reactor. It has to be replaced before the reactor can start up again.</summary>
        public ThingDef stolenPart;
        public int stolenCount = 4;

        /// <summary>How long it takes a single raider to get the parts out.</summary>
        public int ticksToStrip = 2500;

        public override bool IsOnlyReasonFor(Map map)
        {
            return ShipTheftUtility.StartingReactorsOn(map).Any() && !ShipTakeoverUtility.IsReasonForRaids(map);
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing.Spawned && ShipTheftUtility.IsStartingReactor(thing);
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return ShipTheftUtility.StartingReactorsOn(map);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_ShipTheft();
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (stolenPart == null || stolenCount <= 0)
            {
                yield return "stolenPart is missing, or stolenCount isn't more than 0";
            }
        }
    }
}
