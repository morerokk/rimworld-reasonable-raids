using System.Collections.Generic;
using System.Linq;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>They look for people, finish off anyone who's down, and leave when they can't find anyone anymore.</summary>
    public class RaidPlan_HuntSurvivors : RaidPlan_Exterminate
    {
        public int searchTicks;
        private int attackedInTick = -1;

        protected override DutyDef Duty => ExterminateDefOf.RR_HuntSurvivors;

        public override IEnumerable<Thing> Targets(Map map) => SurvivorHuntUtility.Survivors(map);

        protected override void UpdateProgress(Map map, bool attacking)
        {
            if (!attacking || lastTargetTick < 0)
            {
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (attackedInTick < 0)
            {
                attackedInTick = now;
            }
            else if (lastTargetTick < now)
            {
                outcome = RaidOutcome.Satisfied;
            }
            else if (now > attackedInTick + searchTicks)
            {
                outcome = RaidOutcome.GaveUp;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref searchTicks, "searchTicks", 0);
            Scribe_Values.Look(ref attackedInTick, "attackedInTick", -1);
        }
    }
}
