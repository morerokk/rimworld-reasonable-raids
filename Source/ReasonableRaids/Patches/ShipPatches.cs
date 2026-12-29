using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.ShipTheft;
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
}
