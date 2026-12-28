using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Goals;

namespace Rokk.ReasonableRaids.Exterminate
{
    public class RaidGoalWorker_BreakDefence : RaidGoalWorker
    {
        /// <summary>The part of the colony's defence that has to be taken out before they move on.</summary>
        public float defenceToBreak = 0.5f;

        public DefenceStrengths strengths = new DefenceStrengths();

        /// <summary>They also move on if there's been nothing left that they can get to for this long.</summary>
        public int ticksWithoutTargets = 15000;

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            return new RaidPlan_BreakDefence { goal = def, faction = parms.faction, huntersFollow = RaidGoalSelector.RollFor(ExterminateDefOf.RR_SurvivorHunt) };
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (defenceToBreak <= 0f || defenceToBreak > 1f)
            {
                yield return "defenceToBreak has to be more than 0 and at most 1";
            }
        }
    }
}
