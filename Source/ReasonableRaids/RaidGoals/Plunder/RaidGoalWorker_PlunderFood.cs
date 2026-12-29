using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Plunder
{
    /// <summary>They're desperate for food. Loot is measured in nutrition.</summary>
    public class RaidGoalWorker_PlunderFood : RaidGoalWorker_Plunder
    {
        /// <summary>Multiplies the selection weight for factions that live off the land (medieval tech and below).</summary>
        public float lowTechFactor = 1.5f;

        /// <summary>Multiplies the selection weight for factions that are unlikely to go hungry (spacer tech and above).</summary>
        public float highTechFactor = 0.25f;

        /// <summary>Multiplies the selection weight in winter, and while something is killing everyone's crops.</summary>
        public float hardTimesFactor = 2f;

        public override float AmountOf(Thing thing)
        {
            return thing.GetStatValue(StatDefOf.Nutrition) * thing.stackCount;
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToString("F0");
        }

        protected override bool IsWantedKind(Thing thing)
        {
            // Leaves out animal feed, and things like beer that aren't really food
            return thing.def.EverHaulable
                && thing.def.IsNutritionGivingIngestible
                && !thing.def.IsDrug
                && thing.def.ingestible.HumanEdible
                && thing.def.ingestible.preferability > FoodPreferability.DesperateOnlyForHumanlikes;
        }

        public override float SelectionWeight(IncidentParms parms)
        {
            float weight = base.SelectionWeight(parms);
            TechLevel techLevel = parms.faction.def.techLevel;
            if (techLevel <= TechLevel.Medieval)
            {
                weight *= lowTechFactor;
            }
            else if (techLevel >= TechLevel.Spacer)
            {
                weight *= highTechFactor;
            }
            return AreTimesHard((Map)parms.target) ? weight * hardTimesFactor : weight;
        }

        public override bool IsUsefulTo(List<Pawn> raiders)
        {
            // Some mods have factions of robots
            return raiders.Any(raider => raider.RaceProps.Humanlike && raider.needs?.food != null);
        }

        private static bool AreTimesHard(Map map)
        {
            Season season = GenLocalDate.Season(map);
            return season == Season.Winter || season == Season.PermanentWinter
                || map.gameConditionManager.ConditionIsActive(GameConditionDefOf.VolcanicWinter)
                || map.gameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout);
        }
    }
}
