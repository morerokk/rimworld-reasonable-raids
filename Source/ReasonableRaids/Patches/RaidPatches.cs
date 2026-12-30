using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.RaidGoals;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Patches
{
    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.ResolveRaidStrategy))]
    internal static class Patch_ChooseGoal
    {
        private static void Prefix(IncidentWorker_RaidEnemy __instance, IncidentParms parms, PawnGroupKindDef groupKind)
        {
            // Subclasses are special raids (from DLCs or other mods) that have their own reason
            if (__instance.GetType() == typeof(IncidentWorker_RaidEnemy))
            {
                RaidGoalSelector.ChooseGoal(parms, groupKind);
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryGenerateRaidInfo))]
    internal static class Patch_CheckGoal
    {
        // Other mods can use the same moment to change the raid
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(IncidentParms parms, List<Pawn> pawns, bool __result)
        {
            if (__result && pawns != null)
            {
                RaidGoalSelector.CheckGoal(parms, pawns);
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
    internal static class Patch_ExplainGoalInLetter
    {
        private static void Postfix(IncidentParms parms, ref string __result)
        {
            RaidPlan plan = RaidGoalSelector.PendingPlanFor(parms);
            if (plan == null)
            {
                return;
            }
            if (plan.StartsInPeace && __result.Contains(parms.raidStrategy.arrivalTextEnemy))
            {
                // Vanilla tells the player to prepare for a fight, but these raiders wait in peace first
                __result = __result.Replace(parms.raidStrategy.arrivalTextEnemy, plan.LetterText);
            }
            else
            {
                __result += "\n\n" + plan.LetterText;
            }
            if (plan.dock != null)
            {
                __result += "\n\n" + "ReasonableRaids.RaiderShuttle.LetterHint".Translate(parms.faction.def.pawnsPlural);
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterLabel")]
    internal static class Patch_NameGoalInLetter
    {
        private static void Postfix(IncidentParms parms, ref string __result)
        {
            RaidPlan plan = RaidGoalSelector.PendingPlanFor(parms);
            if (plan != null && !plan.goal.letterLabel.NullOrEmpty())
            {
                __result = plan.goal.letterLabel + ": " + parms.faction.Name;
            }
        }
    }

    [HarmonyPatch(typeof(RaidStrategyWorker), nameof(RaidStrategyWorker.MakeLords))]
    internal static class Patch_StartPlan
    {
        /// <summary>The plan of the raid whose lords are being made right now.</summary>
        internal static RaidPlan planBeingStarted;

        private static void Prefix(IncidentParms parms, List<Pawn> pawns)
        {
            planBeingStarted = RaidGoalSelector.PendingPlanFor(parms);
            if (planBeingStarted != null)
            {
                planBeingStarted.pawnsTotal = pawns.Count;
                Map map = (Map)parms.target;
                map.GetComponent<RaidPlanTracker>().Add(planBeingStarted);
                planBeingStarted.SendShuttle(map);
                planBeingStarted.Notify_RaidStarted(map, pawns);
            }
        }

        private static void Finalizer()
        {
            planBeingStarted = null;
        }
    }

    [HarmonyPatch]
    internal static class Patch_ApplyPlanToLord
    {
        // All vanilla strategies that raids with a goal can use end up in one of these
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(LordJob_AssaultColony), nameof(LordJob.CreateGraph));
            yield return AccessTools.Method(typeof(LordJob_StageThenAttack), nameof(LordJob.CreateGraph));
            yield return AccessTools.Method(typeof(LordJob_Siege), nameof(LordJob.CreateGraph));
        }

        private static void Postfix(LordJob __instance, StateGraph __result)
        {
            // Sieges and staged attacks contain another lord job, which has no lord of its own. Only the outer one matters.
            Lord lord = __instance.lord;
            if (lord == null)
            {
                return;
            }
            RaidPlan plan = Patch_StartPlan.planBeingStarted;
            if (plan != null)
            {
                plan.lordIds.Add(lord.loadID);
            }
            else
            {
                plan = lord.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord);
            }
            if (plan == null)
            {
                return;
            }
            plan.ModifyGraph(lord, __result);
            if (plan.dock != null)
            {
                RaidGraphUtility.LeaveByShuttle(__result);
            }
        }
    }

    [HarmonyPatch(typeof(Lord), nameof(Lord.Notify_PawnLost))]
    internal static class Patch_TrackLostPawns
    {
        // Has to be a prefix, because the lord may already be gone afterwards
        private static void Prefix(Lord __instance, Pawn pawn, PawnLostCondition cond)
        {
            if (__instance.ownedPawns.Contains(pawn))
            {
                __instance.Map.GetComponent<RaidPlanTracker>()?.PlanFor(__instance)?.Notify_PawnLost(pawn, cond);
            }
        }
    }
}
