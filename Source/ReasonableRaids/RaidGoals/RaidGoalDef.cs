using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals
{
    /// <summary>Why a raid happens. Decides which strategies fit, and when the raiders leave.</summary>
    public class RaidGoalDef : Def
    {
        public float selectionWeight = 1f;

        /// <summary>Strategies that fit this goal. Leave empty to allow whatever vanilla would pick.</summary>
        public List<RaidStrategyDef> strategies;

        /// <summary>Only factions that believe in at least one of these can have this goal. Leave empty to allow any faction.</summary>
        public List<MemeDef> factionMemes;

        /// <summary>Only factions that are at least this advanced can have this goal.</summary>
        public TechLevel minTechLevel = TechLevel.Undefined;

        /// <summary>Whether this goal is for mechanoids instead of people. They never share goals.</summary>
        public bool forMechanoids;

        /// <summary>
        /// Whether raids in space can have this goal. The raiders leave with a shuttle there, because they can't walk off the map.
        /// Goals of other mods have to use <see cref="Escape.EscapeUtility"/> for that.
        /// </summary>
        public bool possibleInSpace;

        /// <summary>Holds the goal's logic and its tuning values.</summary>
        public RaidGoalWorker worker = new RaidGoalWorker();

        // In these texts, {0} is the plural name of the raiders and {1} is the faction name.
        // letterText can also use {2} and {3}, which are described by the goal's plan.
        [MustTranslate]
        public string letterText;
        /// <summary>Replaces vanilla's "Raid" or "Siege" in the title of the letter. Optional.</summary>
        [MustTranslate]
        public string letterLabel;
        [MustTranslate]
        public string satisfiedMessage;
        [MustTranslate]
        public string lossesMessage;
        [MustTranslate]
        public string gaveUpMessage;

        // Only for raiders who can be talked to. Leave these empty for raiders who can't.
        /// <summary>The menu option to offer the raiders what they want. {0} is what they want.</summary>
        [MustTranslate]
        public string offerLabel;
        [MustTranslate]
        public string paidOffMessage;

        public bool CanBePaidOff => !offerLabel.NullOrEmpty();

        public bool Fits(Faction faction)
        {
            return forMechanoids ? faction == Faction.OfMechanoids : faction.def.humanlikeFaction && faction.def.techLevel >= minTechLevel && FitsBeliefsOf(faction);
        }

        private bool FitsBeliefsOf(Faction faction)
        {
            return factionMemes.NullOrEmpty()
                || (faction.ideos?.PrimaryIdeo is Ideo ideo && factionMemes.Any(ideo.HasMeme));
        }

        public override void ResolveReferences()
        {
            base.ResolveReferences();
            worker.def = this;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (letterText.NullOrEmpty())
            {
                yield return "letterText is empty, so players can't see why the raid is happening";
            }
            if (offerLabel.NullOrEmpty() != paidOffMessage.NullOrEmpty())
            {
                yield return "offerLabel and paidOffMessage only work together";
            }
            foreach (string error in worker.ConfigErrors())
            {
                yield return error;
            }
        }
    }
}
