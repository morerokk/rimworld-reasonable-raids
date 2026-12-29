using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.RaidGoals.Retaliate;
using Verse;

namespace Rokk.ReasonableRaids.Patches
{
    [HarmonyPatch(typeof(Faction), nameof(Faction.TryAffectGoodwillWith))]
    internal static class Patch_RememberHarm
    {
        private static void Prefix(Faction __instance, Faction other, HistoryEventDef reason, out int? __state)
        {
            __state = null;
            if (reason != null && other != null && (__instance.IsPlayer || other.IsPlayer) && __instance != other && GrudgeTracker.TryGetGrievanceFor(reason, out _))
            {
                __state = __instance.BaseGoodwillWith(other);
            }
        }

        private static void Postfix(Faction __instance, Faction other, HistoryEventDef reason, int? __state)
        {
            // How much was really lost, because goodwill can't go below -100 and never changes for permanent enemies
            int lost = __state is int before ? before - __instance.BaseGoodwillWith(other) : 0;
            if (lost > 0 && GrudgeTracker.TryGetGrievanceFor(reason, out GrievanceDef grievance))
            {
                GrudgeTracker.Current?.Add(__instance.IsPlayer ? other : __instance, grievance, grievance.severity + lost * grievance.severityPerGoodwill);
            }
        }
    }

    [HarmonyPatch(typeof(SettlementDefeatUtility), nameof(SettlementDefeatUtility.CheckDefeated))]
    internal static class Patch_RememberDestroyedSettlement
    {
        private static void Prefix(Settlement factionBase, out bool __state)
        {
            __state = factionBase.Destroyed;
        }

        private static void Postfix(Settlement factionBase, bool __state)
        {
            if (!__state && factionBase.Destroyed)
            {
                GrudgeUtility.RememberDestruction(factionBase);
            }
        }
    }

    [HarmonyPatch(typeof(Site), "CheckAllEnemiesDefeated")]
    internal static class Patch_RememberRaidedWorksite
    {
        private static void Prefix(bool ___allEnemiesDefeatedSignalSent, out bool __state)
        {
            __state = ___allEnemiesDefeatedSignalSent;
        }

        private static void Postfix(Site __instance, bool ___allEnemiesDefeatedSignalSent, bool __state)
        {
            // Without hostility, there were never any enemies to defeat
            if (!__state && ___allEnemiesDefeatedSignalSent
                && __instance.Faction != null && __instance.Faction.HostileTo(Faction.OfPlayer))
            {
                GrudgeUtility.RememberDestruction(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "TryResolveRaidFaction")]
    internal static class Patch_ClaimRaidForRevenge
    {
        private static void Prefix(IncidentWorker_RaidEnemy __instance, IncidentParms parms)
        {
            if (parms.faction == null
                && __instance.GetType() == typeof(IncidentWorker_RaidEnemy)
                && RaidGoalSelector.IsOrdinaryRaid(parms)
                // Revenge can wait if there's something more important going on
                && RaidGoalSelector.OnlyReasonFor((Map)parms.target) == null
                && GrudgeTracker.Current is GrudgeTracker tracker
                && RaidGoalSelector.RollFor(RaidGoalDefOf.RR_Retaliation)
                && tracker.TryFindAvenger(parms, faction => __instance.FactionCanBeGroupSource(faction, parms), out Faction avenger))
            {
                parms.faction = avenger;
                RaidGoalSelector.AllowGoal(parms, RaidGoalDefOf.RR_Retaliation);
            }
        }
    }
}
