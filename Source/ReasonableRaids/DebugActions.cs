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
            // Some goals only make sense for certain factions, for example because of their beliefs or because you hold their people
            if (Find.FactionManager.AllFactionsVisible
                .Where(faction => faction.def.humanlikeFaction && faction.HostileTo(Faction.OfPlayer)
                    && goal.worker.SelectionWeight(new IncidentParms { target = parms.target, points = points, faction = faction }) > 0f)
                .TryRandomElement(out Faction fittingFaction))
            {
                parms.faction = fittingFaction;
            }
            else
            {
                Log.Warning($"[Reasonable Raids] {goal.defName} doesn't make sense for any enemy faction right now. Trying it with a random one.");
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
