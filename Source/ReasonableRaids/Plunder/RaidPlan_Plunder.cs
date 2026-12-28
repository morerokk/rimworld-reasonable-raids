using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Plunder
{
    public class RaidPlan_Plunder : RaidPlan
    {
        public IntVec3 stash;
        private bool stashIsReachable;
        public float wanted;
        public float secured;
        public float maxLosses;
        public int patienceTicks;
        private int movedInTick = -1;

        public RaidGoalWorker_Plunder Worker => (RaidGoalWorker_Plunder)goal.worker;

        protected override string LetterDetail => Worker.FormatAmount(wanted);

        public void Notify_MovedIn()
        {
            if (movedInTick < 0)
            {
                movedInTick = Find.TickManager.TicksGame;
            }
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            int assaultIndex = graph.lordToils.FindIndex(toil => toil is LordToil_AssaultColony);
            if (assaultIndex < 0)
            {
                Log.Warning($"[Reasonable Raids] Can't turn {lord.LordJob} into a plunder raid, because it never assaults the colony.");
                return;
            }

            // The plunder toil takes the exact place of the assault toil, because the game expects the first toil
            // to be the starting one
            LordToil assault = graph.lordToils[assaultIndex];
            LordToil plunder = new LordToil_Plunder(this) { useAvoidGrid = assault.useAvoidGrid };
            graph.lordToils[assaultIndex] = plunder;

            foreach (Transition transition in graph.transitions)
            {
                if (transition.target == assault)
                {
                    transition.target = plunder;
                }
                // Making peace still ends the raid. Vanilla's other reasons to stop assaulting are replaced by the ones below.
                if (transition.sources.Remove(assault) && transition.triggers.Any(trigger => trigger is Trigger_BecameNonHostileToPlayer))
                {
                    transition.sources.Add(plunder);
                }
            }
            graph.transitions.RemoveAll(transition => transition.sources.Count == 0);

            LordToil leave = new LordToil_LeaveWithLoot { useAvoidGrid = true };
            graph.AddToil(leave);
            AddLeaveTransition(graph, plunder, leave, RaidOutcome.Satisfied, goal.satisfiedMessage);
            AddLeaveTransition(graph, plunder, leave, RaidOutcome.TooManyLosses, goal.lossesMessage);
            AddLeaveTransition(graph, plunder, leave, RaidOutcome.GaveUp, goal.gaveUpMessage);
        }

        private void AddLeaveTransition(StateGraph graph, LordToil plunder, LordToil leave, RaidOutcome reason, string message)
        {
            Transition transition = new Transition(plunder, leave);
            transition.AddTrigger(new Trigger_RaidOutcome(this, reason));
            // The tag prevents every group in the raid from sending the same message
            transition.AddPreAction(new TransitionAction_Message(
                message.Formatted(faction.def.pawnsPlural, faction.Name).Resolve().CapitalizeFirst(),
                "RR_PlunderEnded-" + lordIds.FirstOrDefault()));
            graph.AddTransition(transition);
        }

        public override void UpdateProgress(Map map, List<Lord> lords)
        {
            if (movedInTick < 0)
            {
                // Still preparing. Vanilla makes them attack early if they take losses.
                return;
            }

            float carried = lords.Sum(lord => lord.ownedPawns.Sum(Worker.CarriedAmount));
            if (secured + carried >= wanted)
            {
                outcome = RaidOutcome.Satisfied;
            }
            else if (pawnsLost >= pawnsTotal * maxLosses)
            {
                outcome = RaidOutcome.TooManyLosses;
            }
            else if (Find.TickManager.TicksGame > movedInTick + patienceTicks)
            {
                outcome = RaidOutcome.GaveUp;
            }
            else
            {
                UpdateStash(map, lords);
            }
        }

        private void UpdateStash(Map map, List<Lord> lords)
        {
            List<Pawn> landedRaiders = lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned).ToList();
            if (landedRaiders.Count == 0 || (stashIsReachable && Worker.AnyLootNear(stash, map)))
            {
                return;
            }

            bool CanReach(IntVec3 cell) => landedRaiders.Any(pawn => pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly, mode: TraverseMode.PassAllDestroyableThings));
            stashIsReachable = CanReach(stash);
            if (stashIsReachable && Worker.AnyLootNear(stash, map))
            {
                return;
            }

            if (Worker.TryFindBestStash(map, CanReach, out IntVec3 newStash))
            {
                stash = newStash;
                stashIsReachable = true;
                foreach (Lord lord in lords)
                {
                    lord.CurLordToil.UpdateAllDuties();
                }
            }
            else
            {
                outcome = RaidOutcome.GaveUp;
            }
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            base.Notify_PawnLost(pawn, condition);
            if (condition == PawnLostCondition.ExitedMap)
            {
                secured += Worker.CarriedAmount(pawn);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref stash, "stash");
            Scribe_Values.Look(ref stashIsReachable, "stashIsReachable", false);
            Scribe_Values.Look(ref wanted, "wanted", 0f);
            Scribe_Values.Look(ref secured, "secured", 0f);
            Scribe_Values.Look(ref maxLosses, "maxLosses", 0f);
            Scribe_Values.Look(ref patienceTicks, "patienceTicks", 0);
            Scribe_Values.Look(ref movedInTick, "movedInTick", -1);
        }

        public override string ToString()
        {
            return base.ToString() + $", loss limit {maxLosses:P0}, wants {wanted:F0}, secured {secured:F0}, stash {stash}";
        }
    }
}
