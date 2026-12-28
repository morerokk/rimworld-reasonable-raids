using CombatExtended;
using HarmonyLib;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Compat.CombatExtended
{
    /// <summary>
    /// Raiders normally look around for ammo and better weapons. While they're at peace, that would be stealing. While
    /// they're carrying loot or a person, they would drop it.
    /// </summary>
    [HarmonyPatch(typeof(JobGiver_TakeAndEquip), "TryGiveJob")]
    internal static class Patch_NoAmmoHunting
    {
        private static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (NegotiationUtility.IsInPeace(pawn) || CarryUtility.IsCarryingSomethingOff(pawn))
            {
                __result = null;
                return false;
            }
            return true;
        }
    }
}
