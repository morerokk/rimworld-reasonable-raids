using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    /// <summary>One raider takes the reactor apart while the others guard them. Then they run off with the parts.</summary>
    public class RaidPlan_ShipTheft : RaidPlan_Targeted
    {
        /// <summary>When a thief goes down, raiders who are at most this far away try to grab the parts again.</summary>
        private const float PickUpRadius = 25f;

        /// <summary>How far they are with stripping the reactor. If a raider goes down, the next one continues from here.</summary>
        public float ticksStripped;
        /// <summary>The parts that came out of the reactor. Null before that, and once they're off the map.</summary>
        public Thing parts;
        private bool partsGone;

        public RaidGoalWorker_ShipTheft Worker => (RaidGoalWorker_ShipTheft)goal.worker;

        protected override DutyDef Duty => ShipTheftDefOf.RR_StripReactor;

        protected override bool CanContribute(Pawn pawn)
        {
            return CarryUtility.CanCarryOff(pawn);
        }

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            return partsGone || lords.Any(lord => lord.ownedPawns.Any(IsCarryingParts)) ? wanted : 0f;
        }

        protected override bool CanFinishWithoutTargets(Map map)
        {
            // The reactor isn't worth anything to them anymore once the parts are out
            return ArePartsOnGround(map);
        }

        private bool IsCarryingParts(Pawn pawn)
        {
            return parts != null && pawn.carryTracker?.CarriedThing == parts;
        }

        private bool ArePartsOnGround(Map map)
        {
            return parts != null && parts.Spawned && parts.Map == map;
        }

        public override void Update(Map map, List<Lord> lords)
        {
            if (parts != null && parts.Destroyed)
            {
                parts = null;
            }
            if (ArePartsOnGround(map))
            {
                SendSomeoneForParts(lords);
            }
            base.Update(map, lords);
        }

        // Also while they're already leaving, because whoever carries the parts can be stopped on the way out
        private void SendSomeoneForParts(List<Lord> lords)
        {
            List<Pawn> raiders = lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned && !pawn.Downed).ToList();
            if (raiders.Any(pawn => pawn.CurJobDef == JobDefOf.Steal && pawn.CurJob.targetA.Thing == parts))
            {
                return;
            }
            IEnumerable<Pawn> candidates = raiders
                .Where(pawn => CanContribute(pawn)
                    && !pawn.InMentalState
                    && pawn.Position.InHorDistOf(parts.Position, PickUpRadius)
                    && !GenAI.InDangerousCombat(pawn)
                    && pawn.CanReserveAndReach(parts, PathEndMode.ClosestTouch, Danger.Deadly))
                .OrderBy(pawn => pawn.Position.DistanceToSquared(parts.Position));
            foreach (Pawn pawn in candidates)
            {
                if (RCellFinder.TryFindBestExitSpot(pawn, out IntVec3 exit, TraverseMode.PassAllDestroyableThings))
                {
                    Job job = JobMaker.MakeJob(JobDefOf.Steal, parts, exit);
                    job.count = parts.stackCount;
                    pawn.jobs.StartJob(job, JobCondition.InterruptForced);
                    return;
                }
            }
        }

        /// <summary>The parts come out, which shuts down the reactor.</summary>
        public void FinishStripping(Pawn raider, Building reactor)
        {
            Thing removed = ThingMaker.MakeThing(Worker.stolenPart);
            removed.stackCount = Worker.stolenCount;
            GenPlace.TryPlaceThing(removed, raider.Position, raider.Map, ThingPlaceMode.Near, out parts);
            parts?.SetForbidden(true, warnOnFail: false);

            reactor.GetComp<CompHibernatable>().State = HibernatableStateDefOf.Hibernating;
            reactor.GetComp<CompMissingParts>()?.Remove(Worker.stolenPart, Worker.stolenCount);
            Find.LetterStack.ReceiveLetter(
                "ReasonableRaids.ShipTheft.StrippedLabel".Translate(),
                "ReasonableRaids.ShipTheft.StrippedText".Translate(faction.def.pawnsPlural, faction.NameColored, GenLabel.ThingLabel(Worker.stolenPart, null, Worker.stolenCount), reactor.LabelShort).Resolve().CapitalizeFirst(),
                LetterDefOf.NegativeEvent,
                reactor);
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            base.Notify_PawnLost(pawn, condition);
            if (condition == PawnLostCondition.ExitedMap && IsCarryingParts(pawn))
            {
                partsGone = true;
                parts = null;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving && parts != null && parts.Destroyed)
            {
                parts = null;
            }
            Scribe_Values.Look(ref ticksStripped, "ticksStripped", 0f);
            Scribe_References.Look(ref parts, "parts");
            Scribe_Values.Look(ref partsGone, "partsGone", false);
        }

        public override string ToString()
        {
            return base.ToString() + $", stripped {ticksStripped:F0}/{Worker.ticksToStrip}, parts {parts.ToStringSafe()}, gone {partsGone}";
        }
    }
}
