using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>A raid that always has the goal to hunt survivors. Only happens after a raid that broke the colony's defence.</summary>
    public class IncidentWorker_SurvivorHunt : IncidentWorker_RaidEnemy
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            // The mechanoids can be shut down for good in the meantime, and the colonists can leave
            // Someone may have turned them off after they were announced
            return Core.Settings.ChanceOf(ExterminateDefOf.RR_SurvivorHunt) > 0f
                && parms.target is Map map
                && parms.faction != null
                && parms.faction.HostileTo(Faction.OfPlayer)
                && FactionCanBeGroupSource(parms.faction, parms, desperate: true)
                && SurvivorHuntUtility.Survivors(map).Any();
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            // Only missing if someone starts this with the game's own debug actions
            parms.faction ??= Faction.OfMechanoids;
            if (parms.faction == null)
            {
                return false;
            }
            // How many hunters come depends on who's still there right now
            return RaidGoalSelector.TryUseGoal(ExterminateDefOf.RR_SurvivorHunt, parms, PawnGroupKindDefOf.Combat) && base.TryExecuteWorker(parms);
        }
    }
}
