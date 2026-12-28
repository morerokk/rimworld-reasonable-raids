using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using RimWorld.QuestGen;
using Rokk.ReasonableRaids.Compat;
using Verse;

namespace Rokk.ReasonableRaids.Goals
{
    /// <summary>Picks a goal for a raid once its faction is known, but before its strategy is known.</summary>
    public static class RaidGoalSelector
    {
        // Raids are generated in one go, so the plan only has to live as long as the incident's parameters do
        private static readonly ConditionalWeakTable<IncidentParms, RaidPlan> pendingPlans = new ConditionalWeakTable<IncidentParms, RaidPlan>();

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
                && parms.target is Map map && map.IsPlayerHome && map.CanEverExit
                && parms.attackTargets.NullOrEmpty()
                && parms.controllerPawn == null
                && parms.pawnKind == null
                && parms.quest == null
                && parms.questTag.NullOrEmpty()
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
                : DefDatabase<RaidGoalDef>.AllDefsListForReading.ToList();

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

            RaidPlan plan = goal.worker.TryMakePlan(parms);
            if (plan == null)
            {
                return false;
            }

            // If this is still null, vanilla picks a strategy. The plan can also have picked one.
            parms.raidStrategy = strategy ?? parms.raidStrategy;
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
