using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Smash;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.Sabotage
{
    /// <summary>They want to weaken the colony by destroying its power supply and its connection to the outside world.</summary>
    public class RaidGoalWorker_Sabotage : RaidGoalWorker_Smash
    {
        /// <summary>How much smaller the raid is, because saboteurs would rather not be noticed.</summary>
        public float pointsFactor = 0.5f;

        public override float AmountOf(Thing thing)
        {
            return 1f;
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing is Building building
                && building.Faction == Faction.OfPlayer
                && building.def.useHitPoints
                && building.def.destroyable
                // A ship reactor is also a generator, but losing that is a lot worse
                && !building.def.building.shipPart
                && (building is Building_CommsConsole || building.PowerComp is CompPowerPlant || building.PowerComp is CompPowerBattery);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Sabotage { pieces = AllPieces(map, raiders) };
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            RaidPlan plan = base.TryMakePlan(parms);
            if (plan != null)
            {
                parms.points *= pointsFactor;
            }
            return plan;
        }
    }
}
