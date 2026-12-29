using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Plunder
{
    /// <summary>They want to make a quick buck. Loot is measured in market value.</summary>
    public class RaidGoalWorker_PlunderValuables : RaidGoalWorker_Plunder
    {
        /// <summary>Furniture has to be uninstalled first, so it needs to be worth at least this much.</summary>
        public float minFurnitureValue = 500f;

        public override float AmountOf(Thing thing)
        {
            return thing.MarketValue * thing.stackCount;
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToStringMoney("F0");
        }

        protected override bool IsWantedKind(Thing thing)
        {
            if (thing is Building building)
            {
                return building.def.Minifiable && !building.def.building.IsTurret && AmountOf(building) >= minFurnitureValue;
            }
            return thing.def.EverHaulable;
        }
    }
}
