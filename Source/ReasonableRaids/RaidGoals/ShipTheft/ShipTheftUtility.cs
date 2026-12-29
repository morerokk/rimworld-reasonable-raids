using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    public static class ShipTheftUtility
    {
        /// <summary>
        /// Whether this is a ship reactor that's starting up. That can be noticed from far away, which is why the game sends a
        /// lot more raids during that time.
        /// </summary>
        public static bool IsStartingReactor(Thing thing)
        {
            return thing is Building building
                && building.Faction == Faction.OfPlayer
                && building.GetComp<CompHibernatable>() is CompHibernatable hibernatable
                && hibernatable.State == HibernatableStateDefOf.Starting
                && hibernatable.Props.incidentTargetWhileStarting == IncidentTargetTagDefOf.Map_RaidBeacon;
        }

        public static IEnumerable<Building> StartingReactorsOn(Map map)
        {
            return map.listerBuildings.allBuildingsColonist.Where(IsStartingReactor);
        }
    }
}
