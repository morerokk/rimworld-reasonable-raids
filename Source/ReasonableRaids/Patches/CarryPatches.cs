using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Patches
{
    /// <summary>
    /// Raiders who panic drop whatever they're carrying. Vanilla makes an exception for its own thieves and kidnappers, but
    /// recognizes them by a duty that ours don't have. They still run, and take their loot or captive along.
    /// </summary>
    [HarmonyPatch(typeof(MentalStateHandler), nameof(MentalStateHandler.TryStartMentalState))]
    internal static class Patch_KeepCarryingWhenPanicking
    {
        private static bool Prefix(MentalStateDef stateDef, Pawn ___pawn, ref bool __result)
        {
            if (stateDef == MentalStateDefOf.PanicFlee && CarryUtility.IsCarryingSomethingOff(___pawn))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Raiders also drop what they're carrying to jump away from a grenade, even if one of their own threw it. They're already
    /// running, so it's better to just keep going.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_MindState), "Notify_DangerousExploderAboutToExplode")]
    internal static class Patch_KeepCarryingNearGrenades
    {
        private static bool Prefix(Pawn ___pawn)
        {
            return !CarryUtility.IsCarryingSomethingOff(___pawn);
        }
    }
}
