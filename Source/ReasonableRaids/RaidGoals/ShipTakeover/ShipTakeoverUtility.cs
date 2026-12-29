using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.ShipTheft;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTakeover
{
    public static class ShipTakeoverUtility
    {
        /// <summary>Whether raids on this map are about flying off with a ship. If not, they can still be about its reactor.</summary>
        public static bool IsReasonForRaids(Map map)
        {
            return Core.Settings.shipTakeover && ShipTheftUtility.StartingReactorsOn(map).Any(HasAllParts);
        }

        /// <summary>Whether this ship could take off once its reactor is ready.</summary>
        public static bool HasAllParts(Building ship)
        {
            List<Building> parts = PartsOf(ship);
            return ShipUtility.RequiredParts().All(required => parts.Count(part => part.def == required.Key) >= required.Value);
        }

        // The game reuses its list, so it has to be copied
        public static List<Building> PartsOf(Building ship)
        {
            return ShipUtility.ShipBuildingsAttachedTo(ship).ToList();
        }

        public static IEnumerable<Building_CryptosleepCasket> CasketsOf(Building ship)
        {
            return PartsOf(ship).OfType<Building_CryptosleepCasket>();
        }

        public static Job MakeOpenJob(Building_CryptosleepCasket casket)
        {
            Job job = JobMaker.MakeJob(JobDefOf.Open, casket);
            // Normally this needs an order from the player
            job.ignoreDesignations = true;
            return job;
        }

        public static bool IsRaiderInside(Building_Casket casket)
        {
            return casket.ContainedThing is Pawn { IsPrisonerOfColony: false } pawn && pawn.HostileTo(Faction.OfPlayer);
        }

        public static IEnumerable<Pawn> RaidersAboard(Building ship)
        {
            return CasketsOf(ship).Where(IsRaiderInside).Select(casket => (Pawn)casket.ContainedThing);
        }
    }
}
