using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Rokk.ReasonableRaids.Escape;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Patches
{
    /// <summary>
    /// The jobs to steal and kidnap end when the raider walks off the map. In space their exit is next to a shuttle, so there
    /// they step aboard, or wait for the shuttle if they're early.
    /// </summary>
    [HarmonyPatch(typeof(JobDriver_TakeAndExitMap), "MakeNewToils")]
    internal static class Patch_CarryIntoShuttle
    {
        private static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, JobDriver_TakeAndExitMap __instance)
        {
            foreach (Toil toil in __result)
            {
                yield return toil;
            }

            Pawn pawn = __instance.pawn;
            Toil board = ToilMaker.MakeToil("RR_CarryIntoShuttle");
            board.defaultCompleteMode = ToilCompleteMode.Never;
            board.tickAction = delegate
            {
                if (EscapeUtility.ShuttleFor(pawn) is Building_RaiderShuttle shuttle)
                {
                    if (shuttle.OccupiedRect().ExpandedBy(1).Contains(pawn.Position))
                    {
                        shuttle.Board(pawn);
                    }
                    else
                    {
                        __instance.EndJobWith(JobCondition.Incompletable);
                    }
                }
                else if (!EscapeUtility.ExpectsShuttle(pawn))
                {
                    __instance.EndJobWith(JobCondition.Incompletable);
                }
            };
            yield return board;
        }
    }

    /// <summary>The game has a list of places that are heated, like its own shuttles. Without this, captives freeze to death aboard.</summary>
    [HarmonyPatch(typeof(ThingOwnerUtility), nameof(ThingOwnerUtility.TryGetFixedTemperature))]
    internal static class Patch_HeatShuttle
    {
        private const float ShuttleTemperature = 14f;

        private static void Postfix(IThingHolder holder, ref float temperature, ref bool __result)
        {
            if (holder is Building_RaiderShuttle)
            {
                temperature = ShuttleTemperature;
                __result = true;
            }
        }
    }

    /// <summary>
    /// If the player abandons the map, for example by flying off with their gravship, the raiders still get away with whatever is
    /// aboard their shuttle.
    /// </summary>
    [HarmonyPatch(typeof(MapDeiniter), nameof(MapDeiniter.Deinit))]
    internal static class Patch_ShuttleOutlivesMap
    {
        private static void Prefix(Map map)
        {
            if (EscapeDefOf.RR_RaiderShuttle != null)
            {
                foreach (Building_RaiderShuttle shuttle in map.listerThings.ThingsOfDef(EscapeDefOf.RR_RaiderShuttle).Cast<Building_RaiderShuttle>().ToList())
                {
                    shuttle.RemoveContents();
                }
            }
        }
    }
    /// <summary>
    /// Raiders who are aboard the player's gravship when it leaves come along, but vanilla makes them forget what they were
    /// doing. They have no way out there, so they fight.
    /// </summary>
    [HarmonyPatch(typeof(GravshipPlacementUtility), "PostSwapMap")]
    internal static class Patch_StrandRaidersOnGravship
    {
        private static void Postfix(Gravship gravship)
        {
            foreach (IGrouping<Faction, Pawn> raiders in gravship.Pawns
                .Where(pawn => pawn.Spawned && pawn.Faction?.def.humanlikeFaction == true && pawn.HostileTo(Faction.OfPlayer)
                    && !pawn.IsPrisonerOfColony && pawn.GetLord() == null)
                .GroupBy(pawn => pawn.Faction).ToList())
            {
                EscapeUtility.Strand(raiders.Key, raiders.First().Map, raiders.ToList());
            }
        }
    }
}
