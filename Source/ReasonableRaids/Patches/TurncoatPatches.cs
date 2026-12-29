using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.RaidGoals.Turncoat;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.Patches
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SetFaction))]
    internal static class Patch_RememberTurncoat
    {
        private static void Prefix(Pawn __instance, out Faction __state)
        {
            __state = __instance.Faction;
        }

        private static void Postfix(Pawn __instance, Faction newFaction, Faction __state)
        {
            if (Current.ProgramState == ProgramState.Playing && __instance.RaceProps.Humanlike && __state != newFaction)
            {
                TurncoatTracker.Current?.Notify_ChangedFaction(__instance, __state, newFaction);
            }
        }
    }

    [HarmonyPatch(typeof(Building_Door), nameof(Building_Door.PawnCanOpen))]
    internal static class Patch_LetPeacefulLeaversOut
    {
        // Someone who was just handed over can still be deep inside the base. Without this, they'd have to break out.
        private static void Postfix(Pawn p, ref bool __result)
        {
            if (!__result && p.mindState?.duty?.def == TargetedDefOf.RR_LeaveInPeace && p.CanOpenDoors)
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// The game can turn a deadly wound into one that's just barely survivable. Normally that depends on a difficulty setting,
    /// but raiders who came for someone always hold back enough to not kill them on the spot.
    /// </summary>
    [HarmonyPatch(typeof(DamageWorker_AddInjury), "FinalizeAndAddInjury", typeof(Pawn), typeof(Hediff_Injury), typeof(DamageInfo), typeof(DamageWorker.DamageResult))]
    internal static class Patch_DontKillTurncoat
    {
        private static readonly FieldInfo allowInstantKillChance = AccessTools.Field(typeof(Difficulty), nameof(Difficulty.allowInstantKillChance));

        // Changes the chance right where it's read. Changing the difficulty setting itself for a moment would be simpler,
        // but other mods do that too, and it could end up with the wrong value in the player's save.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int pawnIndex = IndexOf<Pawn>(original);
            int damageIndex = IndexOf<DamageInfo>(original);
            bool found = false;
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (instruction.LoadsField(allowInstantKillChance))
                {
                    found = true;
                    yield return new CodeInstruction(OpCodes.Ldarg, pawnIndex);
                    yield return new CodeInstruction(OpCodes.Ldarg, damageIndex);
                    yield return CodeInstruction.Call(typeof(Patch_DontKillTurncoat), nameof(AdjustChance));
                }
            }
            if (!found)
            {
                Log.Warning("[Reasonable Raids] Couldn't find the game's protection against instant kills, so raiders are more likely to kill the turncoat they came for.");
            }
        }

        // The first argument of an instance method is the instance itself
        private static int IndexOf<T>(MethodBase method)
        {
            return method.GetParameters().First(parameter => parameter.ParameterType == typeof(T)).Position + 1;
        }

        private static float AdjustChance(float chance, Pawn pawn, DamageInfo damage)
        {
            return IsWantedAliveBy(damage.Instigator, pawn) ? 0f : chance;
        }

        private static bool IsWantedAliveBy(Thing attacker, Pawn pawn)
        {
            return attacker?.Faction != null
                && pawn.MapHeld?.GetComponent<RaidPlanTracker>() is RaidPlanTracker tracker
                && tracker.Plans.Any(plan => plan is RaidPlan_Turncoat turncoatPlan && turncoatPlan.person == pawn && plan.faction == attacker.Faction);
        }
    }
}
