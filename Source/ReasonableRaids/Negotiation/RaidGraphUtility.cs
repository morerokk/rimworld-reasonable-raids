using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Negotiation
{
    /// <summary>Helps plans to change how vanilla raids behave.</summary>
    public static class RaidGraphUtility
    {
        /// <summary>Whether raiders in this toil are attacking the colony, in any of the ways that vanilla has.</summary>
        public static bool IsAssault(LordToil toil)
        {
            return toil is LordToil_AssaultColony || toil is LordToil_AssaultColonySappers || toil is LordToil_AssaultColonyBreaching;
        }

        /// <summary>Puts a toil in the exact place of another one, including all transitions from and to it.</summary>
        public static void ReplaceToil(StateGraph graph, LordToil original, LordToil replacement)
        {
            graph.lordToils[graph.lordToils.IndexOf(original)] = replacement;
            foreach (Transition transition in graph.transitions)
            {
                if (transition.target == original)
                {
                    transition.target = replacement;
                }
                int sourceIndex = transition.sources.IndexOf(original);
                if (sourceIndex >= 0)
                {
                    transition.sources[sourceIndex] = replacement;
                }
            }
        }

        /// <summary>
        /// Makes raiders do something else instead of attacking the colony. Making peace still ends the raid, but vanilla's
        /// other reasons to stop are removed.
        /// </summary>
        public static void ReplaceAssaults(StateGraph graph, List<LordToil> assaults, LordToil replacement)
        {
            // It takes the exact place of the first assault toil, because the game expects the first toil to be the starting one
            graph.lordToils[graph.lordToils.IndexOf(assaults[0])] = replacement;
            foreach (Transition transition in graph.transitions)
            {
                if (assaults.Contains(transition.target))
                {
                    transition.target = replacement;
                }
                if (transition.sources.RemoveAll(assaults.Contains) > 0 && transition.triggers.Any(trigger => trigger is Trigger_BecameNonHostileToPlayer))
                {
                    transition.sources.Add(replacement);
                }
            }
            graph.transitions.RemoveAll(transition => transition.sources.Count == 0);
        }

        /// <summary>For raids in space, where vanilla has no way to leave.</summary>
        public static void LeaveByShuttle(StateGraph graph)
        {
            foreach (LordToil exit in graph.lordToils.Where(toil => toil is LordToil_ExitMap).ToList())
            {
                ReplaceToil(graph, exit, new LordToil_LeaveInOrder { useAvoidGrid = exit.useAvoidGrid });
            }
        }

        /// <summary>Makes raiders leave once the plan reaches this outcome.</summary>
        /// <param name="message">Can be empty if the player is told in another way.</param>
        public static Transition AddLeaveTransition(RaidPlan plan, StateGraph graph, LordToil from, LordToil leave, RaidOutcome reason, string message)
        {
            Transition transition = new Transition(from, leave);
            transition.AddTrigger(new Trigger_RaidOutcome(plan, reason));
            if (!message.NullOrEmpty())
            {
                // The tag prevents every group in the raid from sending the same message
                transition.AddPreAction(new TransitionAction_Message(
                    message.Formatted(plan.faction.def.pawnsPlural, plan.faction.Name).Resolve().CapitalizeFirst(),
                    "RR_RaidEnded-" + plan.lordIds.FirstOrDefault()));
            }
            graph.AddTransition(transition);
            return transition;
        }

        /// <summary>Makes raiders who are waiting in peace move on once the truce is over.</summary>
        public static void AddTruceOverTransition(RaidPlan plan, StateGraph graph, LordToil prepare, LordToil next, string message)
        {
            Transition transition = new Transition(prepare, next);
            transition.AddTrigger(new Trigger_TruceOver(plan));
            transition.AddPreAction(new TransitionAction_Message(message, MessageTypeDefOf.ThreatBig, "RR_TruceOver-" + plan.lordIds.FirstOrDefault()));
            transition.AddPostAction(new TransitionAction_WakeAll());
            graph.AddTransition(transition);
        }
    }
}
