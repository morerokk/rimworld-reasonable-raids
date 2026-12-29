using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    public class RaidPlan_Abduct : RaidPlan_Targeted
    {
        /// <summary>How many captives have left the map.</summary>
        public int taken;

        protected override DutyDef Duty => AbductDefOf.RR_Abduct;

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            return taken + lords.Sum(lord => lord.ownedPawns.Count(RaidGoalWorker_Abduct.IsCarryingCaptive));
        }

        public override void Update(Map map, List<Lord> lords)
        {
            foreach (Pawn raider in lords.SelectMany(lord => lord.ownedPawns).Where(RaidGoalWorker_Abduct.IsCarryingCaptive))
            {
                TieUp((Pawn)raider.carryTracker.CarriedThing);
            }
            base.Update(map, lords);
        }

        // Raiders drop captives who can walk again, and many captives would recover before they reach the edge of the map
        internal static void TieUp(Pawn captive)
        {
            if (!captive.health.hediffSet.HasHediff(AbductDefOf.RR_TiedUp))
            {
                captive.health.AddHediff(AbductDefOf.RR_TiedUp);
            }
        }

        /// <summary>Whether someone else should go and grab a captive, counting the raiders who are already doing that.</summary>
        public bool NeedsMoreGrabbers(Map map)
        {
            int grabbing = LordsOn(map)
                .Sum(lord => lord.ownedPawns.Count(pawn => pawn.CurJobDef == JobDefOf.Kidnap));
            return taken + grabbing < wanted;
        }

        protected override bool CanContribute(Pawn pawn)
        {
            return CarryUtility.CanCarryOff(pawn);
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            base.Notify_PawnLost(pawn, condition);
            if (condition == PawnLostCondition.ExitedMap && RaidGoalWorker_Abduct.IsCarryingCaptive(pawn))
            {
                taken++;
                PatchUp((Pawn)pawn.carryTracker.CarriedThing);
            }
        }

        /// <summary>
        /// Stops the captive's bleeding. Vanilla only treats people outside the map every 3 hours, so captives would
        /// often bleed to death, and dead captives are of no use to anyone.
        /// </summary>
        internal static void PatchUp(Pawn captive)
        {
            for (int i = 0; i < 30 && captive.health.HasHediffsNeedingTend(); i++)
            {
                TendUtility.DoTend(null, captive, null);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref taken, "taken", 0);
        }

        public override string ToString()
        {
            return base.ToString() + $", taken {taken}";
        }
    }
}
