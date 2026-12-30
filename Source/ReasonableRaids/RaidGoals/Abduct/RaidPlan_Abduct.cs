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
        private const float EscortRadius = 8f;

        // Raiders pick the nearest carrier, but every bodyguard that one already has makes it count as this much further away
        private const float DistancePerEscort = 10f;

        // In case someone with a captive can't get away. They all leave after this, which also lets them break through walls.
        private const int MaxGetawayTicks = 7500;

        /// <summary>How many captives have left the map.</summary>
        public int taken;

        /// <summary>When the raiders had enough captives and started covering each other's escape. -1 if they're still trying.</summary>
        private int getawayTick = -1;

        private RaidGoalWorker_Abduct Worker => (RaidGoalWorker_Abduct)goal.worker;

        public bool IsGettingAway => getawayTick >= 0;

        protected override DutyDef Duty => AbductDefOf.RR_Abduct;

        // Players should know this while they can still save the captives, so it's shown when the getaway starts
        protected override string SatisfiedMessage => null;

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            return taken;
        }

        /// <summary>How many captives this raider has with them.</summary>
        public static int CaptivesHeldBy(Pawn raider)
        {
            return RaidGoalWorker_Abduct.IsCarryingCaptive(raider) ? 1 : 0;
        }

        protected override bool UpdateGetaway(Map map, List<Lord> lords)
        {
            List<Pawn> carriers = lords.SelectMany(lord => lord.ownedPawns).Where(pawn => CaptivesHeldBy(pawn) > 0).ToList();
            bool nobodyLeftToTake = Worker.AllTargets(map, faction).Count == 0;
            if (carriers.Count == 0 && taken > 0 && nobodyLeftToTake)
            {
                outcome = RaidOutcome.Satisfied;
                return true;
            }

            bool hasEnough = carriers.Count > 0 && (nobodyLeftToTake || taken + carriers.Sum(CaptivesHeldBy) >= wanted);
            if (hasEnough != IsGettingAway)
            {
                getawayTick = hasEnough ? Find.TickManager.TicksGame : -1;
                if (hasEnough)
                {
                    Messages.Message(goal.satisfiedMessage.Formatted(faction.def.pawnsPlural, faction.Name).Resolve().CapitalizeFirst(), carriers, MessageTypeDefOf.NeutralEvent);
                }
                foreach (Lord lord in lords)
                {
                    lord.CurLordToil.UpdateAllDuties();
                }
                // Whatever the others were doing would keep them behind
                foreach (Pawn pawn in lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned && CoveredBy(pawn) != null).ToList())
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
            if (hasEnough && Find.TickManager.TicksGame > getawayTick + MaxGetawayTicks)
            {
                outcome = RaidOutcome.Satisfied;
            }
            return hasEnough;
        }

        /// <summary>Once they have enough captives, everyone who doesn't have one becomes a bodyguard of someone who does.</summary>
        public override PawnDuty MakeDutyFor(Pawn pawn)
        {
            if (IsGettingAway && CaptivesHeldBy(pawn) == 0 && FindCarrierToCover(pawn) is Pawn carrier)
            {
                return new PawnDuty(AbductDefOf.RR_CoverCarrier, carrier, EscortRadius);
            }
            return base.MakeDutyFor(pawn);
        }

        private Pawn FindCarrierToCover(Pawn pawn)
        {
            List<Pawn> raiders = LordsOn(pawn.MapHeld).SelectMany(lord => lord.ownedPawns).ToList();
            List<Pawn> carriers = raiders.Where(raider => raider.Spawned && CaptivesHeldBy(raider) > 0).ToList();
            Pawn current = CoveredBy(pawn);
            if (carriers.Contains(current))
            {
                return current;
            }
            return carriers
                .OrderBy(carrier => carrier.Position.DistanceTo(pawn.PositionHeld) + raiders.Count(raider => CoveredBy(raider) == carrier) * DistancePerEscort)
                .FirstOrDefault();
        }

        private static Pawn CoveredBy(Pawn pawn)
        {
            PawnDuty duty = pawn.mindState.duty;
            return duty?.def == AbductDefOf.RR_CoverCarrier ? duty.focus.Thing as Pawn : null;
        }

        public override void Update(Map map, List<Lord> lords)
        {
            foreach (Pawn raider in lords.SelectMany(lord => lord.ownedPawns).Where(RaidGoalWorker_Abduct.IsCarryingCaptive))
            {
                TieUp((Pawn)raider.carryTracker.CarriedThing, raider);
            }
            base.Update(map, lords);
        }

        // Raiders drop captives who can walk again, and many captives would recover before they reach the edge of the map
        internal static void TieUp(Pawn captive, Pawn captor)
        {
            if (!captive.health.hediffSet.TryGetHediff(out Hediff_TiedUp tiedUp))
            {
                tiedUp = (Hediff_TiedUp)HediffMaker.MakeHediff(AbductDefOf.RR_TiedUp, captive);
                tiedUp.captor = captor;
                captive.health.AddHediff(tiedUp);
            }
            tiedUp.captor = captor;
        }

        /// <summary>Whether someone else should go and grab a captive, counting the raiders who are already doing that.</summary>
        public bool NeedsMoreGrabbers(Map map)
        {
            return taken + LordsOn(map).Sum(lord => lord.ownedPawns.Count(IsGrabbing)) < wanted;
        }

        /// <summary>Whether this raider is busy with a captive, from walking up to them until leaving the map.</summary>
        public static bool IsGrabbing(Pawn raider)
        {
            return raider.CurJobDef == JobDefOf.Kidnap || raider.CurJobDef == AbductDefOf.RR_PatchUpCaptive;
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
            Scribe_Values.Look(ref getawayTick, "getawayTick", -1);
        }

        public override string ToString()
        {
            return base.ToString() + $", taken {taken}, getting away {IsGettingAway}";
        }
    }
}
