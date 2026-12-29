using HarmonyLib;
using Rimatomics;
using RimWorld.Planet;
using Rokk.ReasonableRaids.RaidGoals.Retaliate;
using Verse;

namespace Rokk.ReasonableRaids.Compat.Rimatomics
{
    /// <summary>
    /// Nukes remove settlements and worksites from the world map in their own way. If the player has a map open there, the
    /// nuke lands on that map instead, and vanilla decides whether the place was destroyed.
    /// </summary>
    [HarmonyPatch(typeof(WorldObject_ICBMfission), nameof(WorldObject_ICBMfission.Arrived))]
    internal static class Patch_RememberNuke
    {
        private static void Prefix(WorldObject_ICBMfission __instance, out MapParent __state)
        {
            __state = Find.WorldObjects.MapParentAt(__instance.destinationTile);
        }

        private static void Postfix(MapParent __state)
        {
            if (__state != null && !Find.WorldObjects.Contains(__state))
            {
                GrudgeUtility.RememberDestruction(__state);
            }
        }
    }
}
