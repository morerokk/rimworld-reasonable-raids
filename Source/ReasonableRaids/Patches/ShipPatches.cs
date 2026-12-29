using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.ShipTakeover;
using Rokk.ReasonableRaids.RaidGoals.ShipTheft;
using Verse;

namespace Rokk.ReasonableRaids.Patches
{
    [HarmonyPatch(typeof(ShipUtility), nameof(ShipUtility.ShipStartupGizmos))]
    internal static class Patch_NoStartupWithMissingParts
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, Building building)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                if (CompMissingParts.FindIn(building) is CompMissingParts missing)
                {
                    gizmo.Disable("ReasonableRaids.ShipTheft.MissingParts".Translate(missing.MissingLabel));
                }
                yield return gizmo;
            }
        }
    }

    [HarmonyPatch(typeof(ShipUtility), nameof(ShipUtility.LaunchFailReasons))]
    internal static class Patch_NoLaunchWithRaidersAboard
    {
        // The game only checks whether there's anyone aboard, so otherwise raiders would count as your own crew
        private static IEnumerable<string> Postfix(IEnumerable<string> reasons, Building rootBuilding)
        {
            foreach (string reason in reasons)
            {
                yield return reason;
            }
            if (ShipTakeoverUtility.RaidersAboard(rootBuilding).Any())
            {
                yield return "ReasonableRaids.ShipTakeover.RaidersAboard".Translate();
            }
        }
    }

    [HarmonyPatch(typeof(Building_CryptosleepCasket), nameof(Building_CryptosleepCasket.GetGizmos))]
    internal static class Patch_NoRemoteEjectionOfRaiders
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, Building_CryptosleepCasket __instance)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                if (gizmo is Command_Action command
                    && command.defaultLabel == "CommandPodEject".Translate()
                    && __instance.def.building.shipPart
                    && ShipTakeoverUtility.IsRaiderInside(__instance))
                {
                    command.Disable("ReasonableRaids.ShipTakeover.CantEject".Translate());
                }
                yield return gizmo;
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_PawnsArrive), "CanFireNowSub")]
    internal static class Patch_NoRaidsWhenShipIsCrowded
    {
        private static void Postfix(IncidentWorker_PawnsArrive __instance, IncidentParms parms, ref bool __result)
        {
            if (__result
                && __instance is IncidentWorker_RaidEnemy
                && parms.quest == null
                && parms.target is Map map
                && map.GetComponent<ShipTakeoverTracker>()?.IsCrowded == true)
            {
                __result = false;
            }
        }
    }
}
