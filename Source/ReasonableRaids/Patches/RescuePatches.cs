using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Rescue;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Patches
{
    /// <summary>
    /// Slaves belong to the player's faction, so raiders would normally shoot the people they came to free,
    /// and the slaves would flee from them or fight back.
    /// </summary>
    [HarmonyPatch(typeof(GenHostility), nameof(GenHostility.HostileTo), typeof(Thing), typeof(Thing))]
    internal static class Patch_DontFightOwnSlaves
    {
        private static void Postfix(Thing a, Thing b, ref bool __result)
        {
            if (__result && a is Pawn first && b is Pawn second && (IsRescuerOf(first, second) || IsRescuerOf(second, first)))
            {
                __result = false;
            }
        }

        // This runs very often, so the cheap checks that are almost always false come first
        private static bool IsRescuerOf(Pawn raider, Pawn slave)
        {
            return slave.IsSlaveOfColony
                && slave.SlaveFaction == raider.Faction
                && raider.GetLord() is Lord lord
                && lord.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) is RaidPlan_Rescue;
        }
    }
}
