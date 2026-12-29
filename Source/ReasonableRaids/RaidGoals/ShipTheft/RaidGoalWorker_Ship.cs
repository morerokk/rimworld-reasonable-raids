using System.Linq;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    /// <summary>What all goals that are about a ship have in common. The target is its reactor, and there's always just one.</summary>
    public abstract class RaidGoalWorker_Ship : RaidGoalWorker_Targeted
    {
        public override float AmountOf(Thing thing)
        {
            return 1f;
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToString("F0");
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            return 1f;
        }

        protected override bool TryFindCellToStand(Thing thing, out IntVec3 result)
        {
            // There can be closed gaps between the parts of a ship. The biggest room is the side they can walk up to.
            Map map = thing.Map;
            result = GenAdj.CellsAdjacentCardinal(thing)
                .Where(cell => cell.InBounds(map) && cell.Standable(map))
                .OrderByDescending(cell => cell.GetRoom(map)?.CellCount ?? 0)
                .FirstOrFallback(IntVec3.Invalid);
            return result.IsValid;
        }
    }
}
