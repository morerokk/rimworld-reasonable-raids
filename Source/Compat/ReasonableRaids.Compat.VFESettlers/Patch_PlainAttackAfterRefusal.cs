using HarmonyLib;
using RimWorld;
using VFE_Settlers.Utilities;

namespace Rokk.ReasonableRaids.Compat.VFESettlers
{
    /// <summary>
    /// If the player refuses to pay the protection fee, these parameters are used for the raid that follows. That raid already
    /// has a reason, so it shouldn't get one of our goals. Raids with a fixed strategy never do.
    /// </summary>
    [HarmonyPatch(typeof(UtilityEvent), nameof(UtilityEvent.ProtectionFee))]
    internal static class Patch_PlainAttackAfterRefusal
    {
        private static void Prefix(IncidentParms parms)
        {
            parms.raidStrategy ??= RaidStrategyDefOf.ImmediateAttack;
        }
    }
}
