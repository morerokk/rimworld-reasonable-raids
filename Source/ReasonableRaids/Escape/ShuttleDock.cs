using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Escape
{
    /// <summary>
    /// A place for the raiders' shuttle. It can hang in open space, as long as it touches something the raiders can stand on.
    /// Vanilla would push it to the nearest solid ground instead, which can be inside the player's ship.
    /// </summary>
    public class ShuttleDock : IExposable
    {
        private const int MaxCellsToTry = 400;

        // Raiders often have to blast their way through a door, and there's a lot of fighting around it
        private const int DistanceToDoors = 4;

        public IntVec3 position;
        public Rot4 rotation;

        public CellRect Rect => GenAdj.OccupiedRect(position, rotation, EscapeDefOf.RR_RaiderShuttle.size);

        /// <summary>The cells from where the shuttle can be boarded. There can be a wall in the way.</summary>
        public IEnumerable<IntVec3> BoardingCells(Map map)
        {
            CellRect rect = Rect;
            return rect.ExpandedBy(1).EdgeCells.Where(cell => cell.InBounds(map) && IsSolidGround(cell, map) && rect.Cells.Any(cell.AdjacentToCardinal));
        }

        /// <summary>
        /// Finds the closest dock that can be reached on foot. If there is none, it finds one that can be reached by breaking
        /// through a wall.
        /// </summary>
        public static bool TryFindFor(Map map, IntVec3 colony, out ShuttleDock dock)
        {
            List<IntVec3> edges = map.AllCells
                .Where(cell => IsSolidGround(cell, map) && GenAdj.CardinalDirections.Any(direction => CanDockOn(cell + direction, map)))
                .OrderBy(cell => cell.DistanceToSquared(colony))
                .ToList();
            List<IntVec3> openEdges = edges.Where(cell => cell.Standable(map)).ToList();
            return TryFindAt(openEdges, TraverseMode.PassDoors, map, colony, DistanceToDoors, out dock)
                || TryFindAt(openEdges, TraverseMode.PassDoors, map, colony, 0, out dock)
                || TryFindAt(edges, TraverseMode.PassAllDestroyableThings, map, colony, DistanceToDoors, out dock)
                || TryFindAt(edges, TraverseMode.PassAllDestroyableThings, map, colony, 0, out dock);
        }

        private static bool TryFindAt(IEnumerable<IntVec3> edges, TraverseMode mode, Map map, IntVec3 colony, int distanceToDoors, out ShuttleDock dock)
        {
            TraverseParms traverseParms = TraverseParms.For(mode);
            dock = edges
                .Where(cell => map.reachability.CanReach(colony, cell, PathEndMode.OnCell, traverseParms))
                .Take(MaxCellsToTry)
                .Select(cell => DockNextTo(cell, map, distanceToDoors))
                .FirstOrDefault(found => found != null);
            return dock != null;
        }

        private static ShuttleDock DockNextTo(IntVec3 cell, Map map, int distanceToDoors)
        {
            foreach (IntVec3 direction in GenAdj.CardinalDirections)
            {
                foreach (Rot4 rotation in new[] { Rot4.East, Rot4.North })
                {
                    IntVec2 size = EscapeDefOf.RR_RaiderShuttle.size;
                    bool lengthwise = rotation.IsHorizontal == (direction.x != 0);
                    ShuttleDock dock = new ShuttleDock { position = cell + direction * ((lengthwise ? size.z : size.x) / 2 + 1), rotation = rotation };
                    if (dock.Rect.Cells.All(covered => CanDockOn(covered, map))
                        && (distanceToDoors == 0 || !dock.Rect.ExpandedBy(distanceToDoors).ClipInsideMap(map).Cells.Any(near => near.GetDoor(map) != null)))
                    {
                        return dock;
                    }
                }
            }
            return null;
        }

        private static bool IsSolidGround(IntVec3 cell, Map map)
        {
            // Some mods let people float through open space, so whether it's passable says nothing
            TerrainDef terrain = cell.GetTerrain(map);
            return !terrain.exposesToVacuum && terrain.passability != Traversability.Impassable;
        }

        private static bool CanDockOn(IntVec3 cell, Map map)
        {
            if (!cell.InBounds(map) || cell.Fogged(map) || cell.Roofed(map) || cell.GetEdifice(map) != null)
            {
                return false;
            }
            if (cell.GetThingList(map).Any(thing => thing is Skyfaller || thing is IActiveTransporter || thing.def.preventSkyfallersLandingOn))
            {
                return false;
            }
            TerrainDef terrain = cell.GetTerrain(map);
            return terrain.exposesToVacuum
                || (terrain.passability != Traversability.Impassable && !terrain.IsWater && cell.SupportsStructureType(map, EscapeDefOf.RR_RaiderShuttle.terrainAffordanceNeeded));
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref position, "position");
            Scribe_Values.Look(ref rotation, "rotation");
        }

        public override string ToString()
        {
            return $"{position} {rotation.ToStringHuman()}";
        }
    }
}
