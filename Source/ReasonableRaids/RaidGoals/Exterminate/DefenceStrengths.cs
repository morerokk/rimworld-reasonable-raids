using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Exterminate
{
    /// <summary>How much everyone and everything that can fight counts for in a colony's defence.</summary>
    public class DefenceStrengths
    {
        /// <summary>For people who can't fight at all. They still count a little, because they can take care of the others.</summary>
        public float nonviolentPerson = 10f;
        public float person = 20f;
        /// <summary>For each level of shooting or melee, whichever is higher.</summary>
        public float perSkillLevel = 3f;

        /// <summary>For trained animals and mechs that can fight. Multiplied by their combat power.</summary>
        public float perCombatPower = 0.5f;

        /// <summary>Multiplied by the market value of a turret or mortar.</summary>
        public float perTurretValue = 0.1f;
        public FloatRange turretRange = new FloatRange(10f, 80f);

        /// <returns>Zero for anyone who doesn't count.</returns>
        public float StrengthOf(Pawn pawn)
        {
            RaceProperties race = pawn.RaceProps;
            if (race.Humanlike)
            {
                if (pawn.DevelopmentalStage.Baby())
                {
                    return 0f;
                }
                // What someone has in their hands doesn't matter, because that can change at any time
                return pawn.WorkTagIsDisabled(WorkTags.Violent) || pawn.skills == null
                    ? nonviolentPerson
                    : person + perSkillLevel * Mathf.Max(pawn.skills.GetSkill(SkillDefOf.Shooting).Level, pawn.skills.GetSkill(SkillDefOf.Melee).Level);
            }
            bool canFight = race.IsMechanoid ? !race.IsWorkMech : pawn.training?.HasLearned(TrainableDefOf.Release) == true;
            return canFight ? pawn.kindDef.combatPower * perCombatPower : 0f;
        }

        public float StrengthOf(Building_Turret turret)
        {
            // Not the value of this specific one, so a golden turret doesn't count for more
            ThingDef stuff = turret.def.MadeFromStuff ? GenStuff.DefaultStuffFor(turret.def) : null;
            return turretRange.ClampToRange(turret.def.GetStatValueAbstract(StatDefOf.MarketValue, stuff) * perTurretValue);
        }
    }
}
