using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Retaliate
{
    /// <summary>
    /// Something you can do to a faction that makes them want revenge. Severities are the part of your colony that they
    /// want to destroy for it.
    /// </summary>
    public class GrievanceDef : Def
    {
        public float severity;

        /// <summary>Used on top of the severity, for each point of goodwill that you lost by doing this.</summary>
        public float severityPerGoodwill;

        /// <summary>Doing this more than once adds up, but never to more than this.</summary>
        public float maxSeverity = 1f;

        /// <summary>Losing goodwill for any of these reasons causes this grievance.</summary>
        public List<HistoryEventDef> goodwillReasons;

        /// <summary>A lesser grievance that's part of this one, so it shouldn't count separately.</summary>
        public GrievanceDef replaces;

        /// <summary>How long the faction needs to prepare, if this is the first thing they hold against you.</summary>
        public IntRange ticksToPrepare = new IntRange(180000, 360000);

        public float daysToForget = 60f;

        /// <summary>A sentence for the raid's letter. {0} is the name of what you did it to (if any), and {1} is how long ago.</summary>
        [MustTranslate]
        public string deedText;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (deedText.NullOrEmpty())
            {
                yield return "deedText is empty, so players can't see what the raid is for";
            }
            if (daysToForget <= 0f)
            {
                yield return "daysToForget has to be more than 0";
            }
        }
    }
}
