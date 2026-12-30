using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.RaidGoals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Targeted
{
    public abstract class RaidPlan_Targeted : RaidPlan
    {
        /// <summary>Where the raiders are heading.</summary>
        public IntVec3 spot;
        private bool spotIsReachable;
        public float wanted;
        public float maxLosses;
        public int patienceTicks;
        private int movedInTick = -1;

        private RaidGoalWorker_Targeted Worker => (RaidGoalWorker_Targeted)goal.worker;

        protected override string LetterDetail => Worker.FormatAmount(wanted);

        /// <summary>What the raiders do on their way to the spot and once they're there. The duty's focus is the spot.</summary>
        protected abstract DutyDef Duty { get; }

        /// <summary>Whether they're staying for a longer time, so they also have to eat and sleep.</summary>
        public virtual bool IsCamping => false;

        /// <summary>Tells the player that the raiders have what they came for. Can be empty if the plan does that by itself.</summary>
        protected virtual string SatisfiedMessage => goal.satisfiedMessage;

        /// <summary>How much of the wanted amount the raiders have so far.</summary>
        protected abstract float GetProgress(Map map, List<Lord> lords);

        /// <summary>Whether this raider can help reach the goal. The raid ends when there's nobody left who can.</summary>
        protected virtual bool CanContribute(Pawn pawn)
        {
            return true;
        }

        public override bool IsPossibleFor(List<Pawn> raiders)
        {
            return base.IsPossibleFor(raiders) && raiders.Any(CanContribute);
        }

        /// <summary>
        /// Whether the raiders still have something to do when there are no targets left that they can reach.
        /// If not, they give up.
        /// </summary>
        protected virtual bool CanFinishWithoutTargets(Map map)
        {
            return false;
        }

        /// <summary>
        /// Checks whether the raiders only have to get away with what they already have. If so, they don't run out of patience
        /// and don't look for more targets.
        /// </summary>
        protected virtual bool UpdateGetaway(Map map, List<Lord> lords)
        {
            return false;
        }

        public virtual PawnDuty MakeDutyFor(Pawn pawn)
        {
            return new PawnDuty(Duty, spot);
        }

        public void Notify_MovedIn()
        {
            if (movedInTick < 0)
            {
                movedInTick = Find.TickManager.TicksGame;
            }
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            // Usually there's only one, but sappers and breachers have an extra one that comes first. Some mods turn every
            // raid into that.
            List<LordToil> assaults = graph.lordToils.Where(RaidGraphUtility.IsAssault).ToList();
            if (assaults.Count == 0)
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because it never assaults the colony.");
                return;
            }

            LordToil pursue = new LordToil_PursueTargets(this) { useAvoidGrid = assaults[0].useAvoidGrid };
            RaidGraphUtility.ReplaceAssaults(graph, assaults, pursue);

            LordToil prepareInPeace = null;
            if (goal.CanBePaidOff && graph.lordToils.Find(toil => toil is LordToil_Stage) is LordToil stage)
            {
                prepareInPeace = new LordToil_PrepareInPeace(stage.FlagLoc);
                RaidGraphUtility.ReplaceToil(graph, stage, prepareInPeace);
                RaidGraphUtility.AddTruceOverTransition(this, graph, prepareInPeace, pursue, "MessageRaidersBeginningAssault".Translate(faction.def.pawnsPlural.CapitalizeFirst(), faction.Name));
            }

            LordToil leave = new LordToil_LeaveInOrder { useAvoidGrid = true };
            graph.AddToil(leave);
            // Players can give the raiders what they want while they're still preparing
            List<LordToil> preparing = graph.lordToils.Where(toil => toil is LordToil_Stage).ToList();
            RaidGraphUtility.AddLeaveTransition(this, graph, pursue, leave, RaidOutcome.Satisfied, SatisfiedMessage).AddSources(preparing);
            RaidGraphUtility.AddLeaveTransition(this, graph, pursue, leave, RaidOutcome.TooManyLosses, goal.lossesMessage);
            RaidGraphUtility.AddLeaveTransition(this, graph, pursue, leave, RaidOutcome.GaveUp, goal.gaveUpMessage);

            if (prepareInPeace != null)
            {
                LordToil leaveInPeace = new LordToil_LeaveInOrder(inPeace: true) { useAvoidGrid = true };
                graph.AddToil(leaveInPeace);
                RaidGraphUtility.AddLeaveTransition(this, graph, prepareInPeace, leaveInPeace, RaidOutcome.PaidOff, goal.paidOffMessage);
            }
        }

        protected override void UpdateProgress(Map map, List<Lord> lords)
        {
            if (GetProgress(map, lords) >= wanted)
            {
                outcome = RaidOutcome.Satisfied;
            }
            else if (movedInTick < 0)
            {
                // Still preparing. Vanilla makes them attack early if they take losses.
            }
            else if (pawnsLost >= pawnsTotal * maxLosses)
            {
                outcome = RaidOutcome.TooManyLosses;
            }
            else if (UpdateGetaway(map, lords))
            {
                // They stay until everyone who's carrying something is gone
            }
            else if (Find.TickManager.TicksGame > movedInTick + patienceTicks || !lords.Any(lord => lord.ownedPawns.Any(CanContribute)))
            {
                outcome = RaidOutcome.GaveUp;
            }
            else
            {
                UpdateSpot(map, lords);
            }
        }

        private void UpdateSpot(Map map, List<Lord> lords)
        {
            List<Pawn> landedRaiders = lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned).ToList();
            if (landedRaiders.Count == 0 || (spotIsReachable && Worker.AnyTargetAt(spot, map, faction)))
            {
                return;
            }

            bool CanReach(IntVec3 cell) => landedRaiders.Any(pawn => pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly, mode: TraverseMode.PassAllDestroyableThings));
            spotIsReachable = CanReach(spot);
            if (spotIsReachable && Worker.AnyTargetAt(spot, map, faction))
            {
                return;
            }

            if (Worker.TryFindBestSpot(map, faction, CanReach, out IntVec3 newSpot))
            {
                spot = newSpot;
                spotIsReachable = true;
                foreach (Lord lord in lords)
                {
                    lord.CurLordToil.UpdateAllDuties();
                }
            }
            else if (!CanFinishWithoutTargets(map))
            {
                outcome = RaidOutcome.GaveUp;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref spot, "spot");
            Scribe_Values.Look(ref spotIsReachable, "spotIsReachable", false);
            Scribe_Values.Look(ref wanted, "wanted", 0f);
            Scribe_Values.Look(ref maxLosses, "maxLosses", 0f);
            Scribe_Values.Look(ref patienceTicks, "patienceTicks", 0);
            Scribe_Values.Look(ref movedInTick, "movedInTick", -1);
        }

        public override string ToString()
        {
            return base.ToString() + $", loss limit {maxLosses:P0}, wants {wanted:F0}, spot {spot}";
        }
    }
}
