using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Retaliate
{
    public static class GrudgeUtility
    {
        /// <summary>
        /// Gives a faction a grudge for losing a settlement or worksite because of the player. Mods can have their own ways
        /// of destroying those, which vanilla's checks don't notice.
        /// </summary>
        public static void RememberDestruction(WorldObject destroyed)
        {
            GrievanceDef grievance = destroyed is Settlement ? RetaliateDefOf.RR_DestroyedSettlement
                : IsWorksite(destroyed) ? RetaliateDefOf.RR_RaidedWorksite
                : null;
            if (grievance != null)
            {
                GrudgeTracker.Current?.Add(destroyed.Faction, grievance, grievance.severity, destroyed.Label);
            }
        }

        public static bool IsWorksite(WorldObject worldObject)
        {
            return worldObject is Site site && site.parts.Any(part => part.def.Worker is SitePartWorker_WorkSite);
        }
    }
}
