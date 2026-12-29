using System.Linq;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.RaidGoals.Exterminate;
using Verse;

namespace Rokk.ReasonableRaids.Patches
{
    [HarmonyPatch(typeof(Building), nameof(Building.Destroy))]
    internal static class Patch_TrackLostTurrets
    {
        // Has to be a prefix, because the building isn't on a map anymore afterwards. Its hitpoints don't say enough,
        // because turrets can explode before they run out.
        private static void Prefix(Building __instance, DestroyMode mode)
        {
            if (__instance is Building_Turret turret
                && turret.Spawned
                && (mode == DestroyMode.KillFinalize || mode == DestroyMode.KillFinalizeLeavingsOnly)
                && turret.Map.GetComponent<RaidPlanTracker>() is RaidPlanTracker tracker)
            {
                foreach (RaidPlan_BreakDefence plan in tracker.Plans.OfType<RaidPlan_BreakDefence>())
                {
                    plan.Notify_TurretDestroyed(turret);
                }
            }
        }
    }
}
