using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;

namespace Rokk.ReasonableRaids
{
    internal static class DebugActions
    {
        [DebugAction("Reasonable Raids", "Execute raid with goal...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static List<DebugActionNode> ExecuteRaidWithGoal()
        {
            List<DebugActionNode> goalNodes = new List<DebugActionNode>();
            foreach (RaidGoalDef goal in DefDatabase<RaidGoalDef>.AllDefs)
            {
                DebugActionNode goalNode = new DebugActionNode(goal.LabelCap);
                foreach (float points in DebugActionsUtility.PointsOptions(extended: false))
                {
                    goalNode.AddChild(new DebugActionNode(points + " points", DebugActionType.Action, () => ExecuteRaid(goal, points)));
                }
                goalNodes.Add(goalNode);
            }
            return goalNodes;
        }

        internal static bool ExecuteRaid(RaidGoalDef goal, float points)
        {
            IncidentParms parms = new IncidentParms { target = Find.CurrentMap, points = points, forced = true };
            if (!goal.factionMemes.NullOrEmpty())
            {
                if (Find.FactionManager.AllFactionsVisible
                    .Where(faction => faction.def.humanlikeFaction && faction.HostileTo(Faction.OfPlayer) && goal.FitsBeliefsOf(faction))
                    .TryRandomElement(out Faction believers))
                {
                    parms.faction = believers;
                }
                else
                {
                    Log.Warning($"[Reasonable Raids] No enemy faction has the right beliefs for {goal.defName}. Using any enemy faction instead.");
                }
            }
            RaidGoalSelector.forcedGoal = goal;
            try
            {
                return IncidentDefOf.RaidEnemy.Worker.TryExecute(parms);
            }
            finally
            {
                RaidGoalSelector.forcedGoal = null;
            }
        }

        [DebugAction("Reasonable Raids", "Log active raid plans", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void LogPlans()
        {
            IReadOnlyList<RaidPlan> plans = Find.CurrentMap.GetComponent<RaidPlanTracker>().Plans;
            Log.Message(plans.Count == 0 ? "[Reasonable Raids] No active raid plans." : "[Reasonable Raids] " + plans.ToStringSafeEnumerable());
        }
    }
}
