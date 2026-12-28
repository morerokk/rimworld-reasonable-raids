using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>
    /// They destroy whatever can fight back, and move on once the colony's defence is broken. If that leaves any survivors,
    /// a smaller group comes back for them later.
    /// </summary>
    public class RaidPlan_BreakDefence : RaidPlan_Exterminate
    {
        private ColonyDefence defence = new ColonyDefence();

        private RaidGoalWorker_BreakDefence Worker => (RaidGoalWorker_BreakDefence)goal.worker;

        protected override DutyDef Duty => ExterminateDefOf.RR_BreakDefence;

        protected override string LetterDetail => Worker.defenceToBreak.ToStringPercent("F0");

        public override IEnumerable<Thing> Targets(Map map) => defence.RemainingTargets(map);

        public override void Notify_RaidStarted(Map map)
        {
            defence.CountAll(map, Worker.strengths);
        }

        /// <summary>Only when it was destroyed by something. Players can also take down their own turrets.</summary>
        public void Notify_TurretDestroyed(Building_Turret turret)
        {
            defence.Notify_TurretDestroyed(turret);
        }

        public bool IsDefenceBroken(Map map)
        {
            // Without anyone left to help the others, it would be over for everyone
            return defence.FractionTakenOut(map) >= Worker.defenceToBreak || defence.AlmostNobodyLeftStanding(map);
        }

        protected override void UpdateProgress(Map map, bool attacking)
        {
            defence.Update(map, Worker.strengths);
            if (!attacking)
            {
                return;
            }
            if (IsDefenceBroken(map))
            {
                bool anySurvivors = SurvivorHuntUtility.Survivors(map).Any();
                outcome = anySurvivors ? RaidOutcome.Satisfied : RaidOutcome.GaveUp;
                if (anySurvivors)
                {
                    SurvivorHuntUtility.ScheduleHunt(map, faction);
                }
            }
            else if (Find.TickManager.TicksGame > lastTargetTick + Worker.ticksWithoutTargets)
            {
                outcome = RaidOutcome.GaveUp;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref defence, "defence");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                defence ??= new ColonyDefence();
            }
        }

        public override string ToString()
        {
            return base.ToString() + $", {defence}";
        }
    }
}
