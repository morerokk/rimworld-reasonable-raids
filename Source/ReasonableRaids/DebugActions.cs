using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.RaidGoals.Retaliate;
using Rokk.ReasonableRaids.RaidGoals.Turncoat;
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
            // Has to be set before looking for a faction, so goals that are turned off in the settings work too
            RaidGoalSelector.forcedGoal = goal;
            try
            {
                parms.faction = goal.forMechanoids ? Faction.OfMechanoids : FindFactionFor(goal, parms);
                return IncidentDefOf.RaidEnemy.Worker.TryExecute(parms);
            }
            finally
            {
                RaidGoalSelector.forcedGoal = null;
            }
        }

        // Some goals only make sense for certain factions, for example because of their beliefs or because you hold their people
        private static Faction FindFactionFor(RaidGoalDef goal, IncidentParms parms)
        {
            if (!Find.FactionManager.AllFactionsVisible
                .Where(faction => faction.HostileTo(Faction.OfPlayer)
                    && goal.worker.SelectionWeight(new IncidentParms { target = parms.target, points = parms.points, faction = faction }) > 0f)
                .TryRandomElement(out Faction fittingFaction))
            {
                Log.Warning($"[Reasonable Raids] {goal.defName} doesn't make sense for any enemy faction right now. Trying it with a random one.");
            }
            return fittingFaction;
        }

        [DebugAction("Reasonable Raids", "Make selected colonist a turncoat of...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static List<DebugActionNode> MakeTurncoat()
        {
            return Find.FactionManager.AllFactionsVisible
                .Where(faction => faction.def.humanlikeFaction && faction.HostileTo(Faction.OfPlayer))
                .Select(faction => new DebugActionNode(faction.Name, DebugActionType.Action, () => MakeTurncoat(faction)))
                .ToList();
        }

        private static void MakeTurncoat(Faction faction)
        {
            if (Find.Selector.SingleSelectedThing is Pawn { IsColonist: true } colonist)
            {
                TurncoatTracker.Current.MakeTurncoat(colonist, faction);
                Log.Message($"[Reasonable Raids] {TurncoatTracker.Current}");
            }
            else
            {
                Messages.Message("Select a colonist first.", MessageTypeDefOf.RejectInput, historical: false);
            }
        }

        [DebugAction("Reasonable Raids", "Give faction a grudge...", allowedGameStates = AllowedGameStates.Playing)]
        private static List<DebugActionNode> GiveGrudge()
        {
            List<DebugActionNode> factionNodes = new List<DebugActionNode>();
            foreach (Faction faction in Find.FactionManager.AllFactionsVisible.Where(faction => !faction.IsPlayer && faction.def.humanlikeFaction))
            {
                DebugActionNode factionNode = new DebugActionNode(faction.Name);
                foreach (GrievanceDef grievance in DefDatabase<GrievanceDef>.AllDefs)
                {
                    factionNode.AddChild(new DebugActionNode(grievance.LabelCap, DebugActionType.Action, () => GiveGrudge(faction, grievance)));
                }
                factionNodes.Add(factionNode);
            }
            return factionNodes;
        }

        private static void GiveGrudge(Faction faction, GrievanceDef def)
        {
            GrudgeTracker tracker = GrudgeTracker.Current;
            // Grievances that depend on goodwill act as if it went from neutral to hostile
            tracker.Add(faction, def, def.severity + 75 * def.severityPerGoodwill, "test");
            // No need to wait until they're done preparing
            if (tracker.Grudges.FirstOrDefault(grudge => grudge.faction == faction) is Grudge added)
            {
                added.readyTick = 0;
            }
        }

        [DebugAction("Reasonable Raids", "Log grudges", allowedGameStates = AllowedGameStates.Playing)]
        private static void LogGrudges()
        {
            IReadOnlyList<Grudge> grudges = GrudgeTracker.Current.Grudges;
            Log.Message(grudges.Count == 0 ? "[Reasonable Raids] No faction holds a grudge." : "[Reasonable Raids] " + grudges.ToStringSafeEnumerable());
        }

        [DebugAction("Reasonable Raids", "Log active raid plans", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void LogPlans()
        {
            IReadOnlyList<RaidPlan> plans = Find.CurrentMap.GetComponent<RaidPlanTracker>().Plans;
            Log.Message(plans.Count == 0 ? "[Reasonable Raids] No active raid plans." : "[Reasonable Raids] " + plans.ToStringSafeEnumerable());
        }
    }
}
