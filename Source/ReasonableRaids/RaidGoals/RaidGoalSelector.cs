using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using RimWorld.QuestGen;
using Rokk.ReasonableRaids.Compat;
using Rokk.ReasonableRaids.Escape;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals
{
    /// <summary>Picks a goal for a raid once its faction is known, but before its strategy is known.</summary>
    public static class RaidGoalSelector
    {
        // Raids are generated in one go, so the plan only has to live as long as the incident's parameters do
        private static readonly ConditionalWeakTable<IncidentParms, RaidPlan> pendingPlans = new ConditionalWeakTable<IncidentParms, RaidPlan>();

        // Goals that already passed the player's chance setting for a raid, before its goal is chosen
        private static readonly ConditionalWeakTable<IncidentParms, RaidGoalDef> goalsAlreadyAllowed = new ConditionalWeakTable<IncidentParms, RaidGoalDef>();

        /// <summary>Usually should only be set by debug actions, to always pick this goal.</summary>
        public static RaidGoalDef forcedGoal;

        public static RaidPlan PendingPlanFor(IncidentParms parms)
        {
            return pendingPlans.TryGetValue(parms, out RaidPlan plan) ? plan : null;
        }

        public static bool CanHaveGoal(IncidentParms parms)
        {
            return IsOrdinaryRaid(parms)
                && parms.faction != null
                && (parms.faction.def.humanlikeFaction || parms.faction == Faction.OfMechanoids)
                && parms.faction.HostileTo(Faction.OfPlayer);
        }

        /// <summary>
        /// Whether nobody has made decisions about this raid yet, apart from its faction. Quests and other scripted raids
        /// already have a reason.
        /// </summary>
        public static bool IsOrdinaryRaid(IncidentParms parms)
        {
            return parms.raidStrategy == null
                // Raiders who can't leave couldn't do anything with their goal
                && parms.target is Map map && map.IsPlayerHome && (map.CanEverExit || EscapeUtility.NeedsShuttle(map))
                && parms.attackTargets.NullOrEmpty()
                && parms.controllerPawn == null
                && parms.pawnKind == null
                && parms.quest == null
                && parms.questTag.NullOrEmpty()
                // The very first raid of a game, which is meant to give new players a fair fight and their first prisoner
                && !parms.raidForceOneDowned
                && parms.canTimeoutOrFlee && parms.canSteal && parms.canKidnap
                && !QuestGen.Working
                && !TutorSystem.TutorialMode;
        }

        public static void ChooseGoal(IncidentParms parms, PawnGroupKindDef groupKind)
        {
            pendingPlans.Remove(parms);
            if (!CanHaveGoal(parms))
            {
                return;
            }

            List<RaidGoalDef> candidates = forcedGoal != null
                ? new List<RaidGoalDef> { forcedGoal }
                : PossibleGoalsFor(parms).Where(goal => IsAllowed(goal, parms)).ToList();
            if (EscapeUtility.NeedsShuttle((Map)parms.target))
            {
                candidates.RemoveAll(goal => !goal.possibleInSpace);
            }

            while (candidates.TryRandomElementByWeight(goal => forcedGoal != null ? 1f : goal.worker.SelectionWeight(parms), out RaidGoalDef goal))
            {
                candidates.Remove(goal);
                if (TryUseGoal(goal, parms, groupKind))
                {
                    return;
                }
            }

            if (forcedGoal != null)
            {
                Log.Warning($"[Reasonable Raids] {forcedGoal.defName} isn't possible for this raid, so it will be a vanilla raid. {parms}");
            }
        }

        private static IEnumerable<RaidGoalDef> PossibleGoalsFor(IncidentParms parms)
        {
            return OnlyReasonFor((Map)parms.target) is RaidGoalDef reason && reason.forMechanoids == (parms.faction == Faction.OfMechanoids)
                ? Gen.YieldSingle(reason)
                : DefDatabase<RaidGoalDef>.AllDefsListForReading;
        }

        /// <summary>The goal that all raids on this map are about right now, or null if they can be about anything.</summary>
        public static RaidGoalDef OnlyReasonFor(Map map)
        {
            return DefDatabase<RaidGoalDef>.AllDefsListForReading.Find(goal => goal.worker.IsOnlyReasonFor(map));
        }

        /// <summary>
        /// Decides whether this raid can have this goal, based on the chance that the player chose for it. That's separate from
        /// the selection weights, because those only say something about goals compared to each other: a goal without any
        /// alternatives would always be picked, no matter how low its weight is.
        /// </summary>
        public static bool RollFor(RaidGoalDef goal)
        {
            return Rand.Chance(Core.Settings.ChanceOf(goal));
        }

        /// <summary>For raids that already exist because of this goal, so it shouldn't depend on chance a second time.</summary>
        public static void AllowGoal(IncidentParms parms, RaidGoalDef goal)
        {
            goalsAlreadyAllowed.AddOrUpdate(parms, goal);
        }

        private static bool IsAllowed(RaidGoalDef goal, IncidentParms parms)
        {
            return (goalsAlreadyAllowed.TryGetValue(parms, out RaidGoalDef allowed) && allowed == goal) || RollFor(goal);
        }

        /// <summary>Drops the goal if it turns out not to fit the raid. Runs once the raiders exist, but before the letter is made.</summary>
        public static void CheckGoal(IncidentParms parms, List<Pawn> raiders)
        {
            RaidPlan plan = PendingPlanFor(parms);
            if (plan == null)
            {
                return;
            }
            string problem = !plan.goal.worker.AllowsStrategy(parms.raidStrategy, parms) ? $"another mod made it use {parms.raidStrategy.defName}"
                : !plan.IsPossibleFor(raiders) ? "these raiders can't do it"
                : SimpleWarrants.IsRaidForWarrant ? "it's after someone with a warrant"
                : null;
            if (problem != null)
            {
                pendingPlans.Remove(parms);
                if (forcedGoal != null)
                {
                    Log.Warning($"[Reasonable Raids] Dropped {plan.goal.defName} for this raid, because {problem}. {parms}");
                }
            }
        }

        /// <summary>Gives the raid this goal, unless it turns out not to be possible.</summary>
        public static bool TryUseGoal(RaidGoalDef goal, IncidentParms parms, PawnGroupKindDef groupKind)
        {
            RaidStrategyDef strategy = null;
            List<RaidStrategyDef> strategies = goal.worker.StrategiesFor(parms).ToList();
            if (strategies.Count > 0
                && !strategies
                    .Where(candidate => CanUseStrategy(candidate, parms, groupKind))
                    .TryRandomElementByWeight(candidate => candidate.Worker.SelectionWeightForFaction((Map)parms.target, parms.faction, parms.points), out strategy))
            {
                return false;
            }

            RaidPlan plan = EscapeUtility.TryFindDock(parms, out ShuttleDock dock) ? goal.worker.TryMakePlan(parms) : null;
            if (plan == null)
            {
                return false;
            }

            // If this is still null, vanilla picks a strategy. The plan can also have picked one.
            parms.raidStrategy = strategy ?? parms.raidStrategy;
            if (dock != null)
            {
                plan.dock = dock;
                EscapeUtility.ChooseLandingSpot(parms);
            }
            pendingPlans.AddOrUpdate(parms, plan);
            return true;
        }

        // Same rules as IncidentWorker_RaidEnemy.ResolveRaidStrategy
        private static bool CanUseStrategy(RaidStrategyDef strategy, IncidentParms parms, PawnGroupKindDef groupKind)
        {
            return strategy.Worker.CanUseWith(parms, groupKind)
                && (parms.raidArrivalMode != null || (strategy.arriveModes != null && strategy.arriveModes.Any(mode => mode.Worker.CanUseWith(parms))));
        }
    }
}
