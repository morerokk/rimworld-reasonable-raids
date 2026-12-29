using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals
{
    /// <summary>Shared logic for a goal. State that belongs to a single raid goes in <see cref="RaidPlan"/>.</summary>
    public class RaidGoalWorker
    {
        public RaidGoalDef def;

        /// <summary>How likely this goal is for this raid. Zero means it makes no sense right now.</summary>
        public virtual float SelectionWeight(IncidentParms parms)
        {
            return def.Fits(parms.faction) ? def.selectionWeight : 0f;
        }

        /// <summary>
        /// Whether raids on this map only happen because of this goal. They never get another goal then: if this one isn't
        /// possible, or if the player made it rare, it's a vanilla raid.
        /// </summary>
        public virtual bool IsOnlyReasonFor(Map map)
        {
            return false;
        }

        /// <summary>The strategies that this raid can use. If this is empty, vanilla picks one.</summary>
        public virtual IEnumerable<RaidStrategyDef> StrategiesFor(IncidentParms parms)
        {
            return def.strategies ?? Enumerable.Empty<RaidStrategyDef>();
        }

        /// <summary>Other mods can still change the strategy after this goal was picked.</summary>
        public bool AllowsStrategy(RaidStrategyDef strategy, IncidentParms parms)
        {
            List<RaidStrategyDef> strategies = StrategiesFor(parms).ToList();
            // Strategies from other mods usually come with a reason of their own
            return strategies.Count > 0 ? strategies.Contains(strategy) : strategy.modContentPack?.IsOfficialMod == true;
        }

        /// <summary>Makes the plan for one raid, or returns null if the goal turns out not to be possible.</summary>
        public virtual RaidPlan TryMakePlan(IncidentParms parms)
        {
            return new RaidPlan { goal = def, faction = parms.faction };
        }

        public virtual IEnumerable<string> ConfigErrors()
        {
            return Enumerable.Empty<string>();
        }
    }
}
