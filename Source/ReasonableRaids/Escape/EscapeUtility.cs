using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Escape
{
    /// <summary>
    /// How raiders get away. Normally that's over the edge of the map. In space there's no such thing, so they need a shuttle.
    /// </summary>
    public static class EscapeUtility
    {
        /// <summary>Whether raiders on this map can only leave with a shuttle.</summary>
        public static bool NeedsShuttle(Map map)
        {
            return ModsConfig.OdysseyActive && !map.CanEverExit && !map.IsPocketMap && map.Biome.inVacuum;
        }

        private static RaidPlan PlanFor(Pawn pawn)
        {
            return pawn.GetLord() is Lord lord ? lord.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) : null;
        }

        /// <summary>The shuttle that this raider can leave with, or null if there is none, or if it hasn't arrived yet.</summary>
        public static Building_RaiderShuttle ShuttleFor(Pawn pawn)
        {
            return PlanFor(pawn)?.shuttle is Building_RaiderShuttle shuttle && shuttle.Spawned && shuttle.Map == pawn.Map ? shuttle : null;
        }

        /// <summary>Whether this raider still has a shuttle to wait for.</summary>
        public static bool ExpectsShuttle(Pawn pawn)
        {
            return PlanFor(pawn)?.shuttle != null;
        }

        /// <summary>Whether this raider can get away without having to break through anything.</summary>
        public static bool CanWalkOut(Pawn pawn)
        {
            return NeedsShuttle(pawn.Map) ? TryFindExit(pawn, out _) : pawn.CanReachMapEdge();
        }

        /// <summary>
        /// Finds the best cell to leave from. Jobs that carry something to the edge of the map work for shuttles too, see
        /// Patch_CarryIntoShuttle.
        /// </summary>
        public static bool TryFindExit(Pawn pawn, out IntVec3 exit, TraverseMode mode = TraverseMode.ByPawn)
        {
            if (!NeedsShuttle(pawn.Map))
            {
                return RCellFinder.TryFindBestExitSpot(pawn, out exit, mode);
            }
            exit = IntVec3.Invalid;
            RaidPlan plan = PlanFor(pawn);
            return plan?.shuttle != null
                && plan.dock.BoardingCells(pawn.Map)
                    .Where(cell => (mode == TraverseMode.PassAllDestroyableThings || cell.Standable(pawn.Map))
                        && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly, mode: mode))
                    .TryMinBy(cell => cell.DistanceToSquared(pawn.Position), out exit);
        }

        /// <summary>Checks whether raiders can get away from this map. The dock stays empty if they don't need a shuttle.</summary>
        public static bool TryFindDock(IncidentParms parms, out ShuttleDock dock)
        {
            Map map = (Map)parms.target;
            dock = null;
            return !NeedsShuttle(map) || (FindMiddleOfColony(map) is { IsValid: true } colony && ShuttleDock.TryFindFor(map, colony, out dock));
        }

        /// <summary>
        /// Keeps the raiders together, and on the same side of open space as the colony. Vanilla can drop them on an asteroid that
        /// isn't connected to anything, which would leave them with nothing to do.
        /// </summary>
        public static void ChooseLandingSpot(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            if (parms.raidArrivalMode == null
                && new[] { PawnsArrivalModeDefOf.EdgeDrop, PawnsArrivalModeDefOf.CenterDrop }
                    .Where(mode => parms.raidStrategy?.arriveModes?.Contains(mode) == true && mode.Worker.CanUseWith(parms))
                    .TryRandomElementByWeight(mode => Mathf.Max(mode.Worker.GetSelectionWeight(parms), 0.01f), out PawnsArrivalModeDef arrivalMode))
            {
                parms.raidArrivalMode = arrivalMode;
            }
            if (!parms.spawnCenter.IsValid)
            {
                IntVec3 colony = FindMiddleOfColony(map);
                IntVec3 distant = DropCellFinder.FindRaidDropCenterDistant(map);
                bool connected = map.reachability.CanReach(colony, distant, PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassAllDestroyableThings));
                parms.spawnCenter = parms.raidArrivalMode == PawnsArrivalModeDefOf.CenterDrop || !connected ? colony : distant;
            }
        }

        private static IntVec3 FindMiddleOfColony(Map map)
        {
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            Vector3 middle = buildings.Count > 0
                ? buildings.Aggregate(Vector3.zero, (sum, building) => sum + building.Position.ToVector3()) / buildings.Count
                : map.Center.ToVector3();
            // Someone could be out on an asteroid, but most people will be at home
            return map.mapPawns.FreeColonistsSpawned
                .Select(colonist => colonist.Position)
                .Where(cell => cell.Standable(map))
                .OrderBy(cell => (cell.ToVector3() - middle).sqrMagnitude)
                .FirstOrFallback(IntVec3.Invalid);
        }

        /// <summary>Makes raiders fight until the end, because they have no way out anymore.</summary>
        public static void Strand(Faction faction, Map map, List<Pawn> raiders)
        {
            foreach (Pawn raider in raiders)
            {
                raider.GetLord()?.Notify_PawnLost(raider, PawnLostCondition.ForcedToJoinOtherLord);
            }
            List<Pawn> able = raiders.Where(raider => raider.Spawned && !raider.Downed && !raider.Dead).ToList();
            if (able.Count > 0)
            {
                LordMaker.MakeNewLord(faction, new LordJob_AssaultColony(faction, canKidnap: false, canTimeoutOrFlee: false, canSteal: false), map, able);
                able.ForEach(raider => raider.jobs.EndCurrentJob(JobCondition.InterruptForced));
            }
        }
    }
}
