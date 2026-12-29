using System.Collections.Generic;
using Rokk.ReasonableRaids.RaidGoals;
using Verse;

namespace Rokk.ReasonableRaids
{
    public class Settings : ModSettings
    {
        /// <summary>Whether raiders with a target break through walls if the way around is too long.</summary>
        public bool humanShortcuts = true;
        public bool mechanoidShortcuts = true;

        /// <summary>Whether raiders try to fly off with the whole ship, instead of only taking parts of its reactor.</summary>
        public bool shipTakeover = false;

        // By name, because defs don't exist yet when the settings are loaded. This also keeps the choice for goals from
        // another mod while that mod is off. Goals that aren't in here have a chance of 1.
        private Dictionary<string, float> goalChances = new Dictionary<string, float>();

        public bool AllowsShortcutsFor(Pawn raider)
        {
            return raider.RaceProps.IsMechanoid ? mechanoidShortcuts : humanShortcuts;
        }

        /// <summary>The chance that a raid can have this goal, if it's possible at all. 0 means never.</summary>
        public float ChanceOf(RaidGoalDef goal)
        {
            return goalChances.TryGetValue(goal.defName, out float chance) ? chance : 1f;
        }

        public void SetChanceOf(RaidGoalDef goal, float chance)
        {
            if (chance >= 1f)
            {
                goalChances.Remove(goal.defName);
            }
            else
            {
                goalChances[goal.defName] = chance;
            }
        }

        public void ResetChances()
        {
            goalChances.Clear();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref humanShortcuts, "humanShortcuts", true);
            Scribe_Values.Look(ref mechanoidShortcuts, "mechanoidShortcuts", true);
            Scribe_Values.Look(ref shipTakeover, "shipTakeover", false);
            Scribe_Collections.Look(ref goalChances, "goalChances", LookMode.Value, LookMode.Value);
            goalChances ??= new Dictionary<string, float>();
        }
    }
}
