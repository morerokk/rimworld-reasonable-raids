using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Rescue;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Patches
{
    /// <summary>Raiders and colonists normally fight on sight. This makes the exceptions that some raid goals need.</summary>
    [HarmonyPatch(typeof(GenHostility), nameof(GenHostility.HostileTo), typeof(Thing), typeof(Thing))]
    internal static class Patch_KeepPeace
    {
        private static void Postfix(Thing a, Thing b, ref bool __result)
        {
            if (__result && a is Pawn first && b is Pawn second && (AreAtPeace(first, second) || AreAtPeace(second, first)))
            {
                __result = false;
            }
        }

        // This runs very often, so the cheap checks that are almost always false come first
        private static bool AreAtPeace(Pawn raider, Pawn colonist)
        {
            return IsPeaceful(raider, colonist) || IsRescuerOf(raider, colonist);
        }

        // Raiders with these duties aren't seen as a threat, but by itself that doesn't stop them from hitting colonists
        // who stand right next to them
        private static bool IsPeaceful(Pawn raider, Pawn colonist)
        {
            DutyDef duty = raider.mindState?.duty?.def;
            return duty != null
                && (duty == NegotiationDefOf.RR_PrepareInPeace || duty == TargetedDefOf.RR_LeaveInPeace)
                && colonist.Faction == Faction.OfPlayer;
        }

        // Slaves belong to the player's faction, so raiders would normally shoot the people they came to free,
        // and the slaves would flee from them or fight back
        private static bool IsRescuerOf(Pawn raider, Pawn slave)
        {
            return slave.IsSlaveOfColony
                && slave.SlaveFaction == raider.Faction
                && raider.GetLord() is Lord lord
                && lord.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) is RaidPlan_Rescue;
        }
    }
}
