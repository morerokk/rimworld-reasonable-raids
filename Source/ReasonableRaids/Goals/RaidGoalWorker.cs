using RimWorld;

namespace Rokk.ReasonableRaids.Goals
{
    /// <summary>Shared logic for a goal. State that belongs to a single raid goes in <see cref="RaidPlan"/>.</summary>
    public class RaidGoalWorker
    {
        public RaidGoalDef def;

        /// <summary>How likely this goal is for this raid. Zero means it makes no sense right now.</summary>
        public virtual float SelectionWeight(IncidentParms parms)
        {
            return def.FitsBeliefsOf(parms.faction) ? def.selectionWeight : 0f;
        }

        /// <summary>Makes the plan for one raid, or returns null if the goal turns out not to be possible.</summary>
        public virtual RaidPlan TryMakePlan(IncidentParms parms)
        {
            return new RaidPlan { goal = def, faction = parms.faction };
        }
    }
}
