using CombatExtended.WorldObjects;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.Retaliate;

namespace Rokk.ReasonableRaids.Compat.CombatExtended
{
    /// <summary>Settlements and worksites can be destroyed with artillery from another map tile.</summary>
    [HarmonyPatch(typeof(HealthComp), nameof(HealthComp.ApplyDamage))]
    internal static class Patch_RememberShelling
    {
        private static void Prefix(HealthComp __instance, out bool __state)
        {
            __state = __instance.parent.Destroyed;
        }

        private static void Postfix(HealthComp __instance, Faction attackingFaction, bool __state)
        {
            if (!__state && __instance.parent.Destroyed && attackingFaction == Faction.OfPlayer)
            {
                GrudgeUtility.RememberDestruction(__instance.parent);
            }
        }
    }
}
