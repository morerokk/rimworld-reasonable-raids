using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.Retaliate
{
    /// <summary>
    /// They want to get even for something you did to them. The worse it was, the more damage they want to do, and the more
    /// losses they're willing to take for it. Severities and damage are both parts of the whole colony.
    /// </summary>
    public class RaidGoalWorker_Retaliate : RaidGoalWorker
    {
        /// <summary>A grudge that's smaller than this isn't worth a raid.</summary>
        public float minSeverity = 0.05f;

        /// <summary>How much damage they want to do is as much as the grudge's severity, but always within this range.</summary>
        public FloatRange damageRange = new FloatRange(0.1f, 0.5f);

        /// <summary>From this severity on, they can also use the strategies for a serious grudge.</summary>
        public float seriousSeverity = 0.25f;
        public List<RaidStrategyDef> seriousStrategies;

        /// <summary>Colonies with fewer hitpoints than this are treated as if they have this many, so a few hits aren't enough.</summary>
        public float minColonyHealth = 3000f;

        /// <summary>How much damage a downed or killed colonist counts for.</summary>
        public float damagePerDowned = 0.02f;
        public float damagePerKilled = 0.05f;

        /// <summary>The part of the raid that has to be lost before the raiders leave, for each severity.</summary>
        public SimpleCurve lossesBeforeLeaving;

        /// <summary>How long the raiders keep trying, counted from the moment they attack.</summary>
        public IntRange ticksBeforeGivingUp = new IntRange(26000, 38000);

        /// <summary>The part of the grudge that remains if they don't manage to get even.</summary>
        public float remainingGrudge = 0.5f;

        public override float SelectionWeight(IncidentParms parms)
        {
            return GrudgeTracker.Current?.ReadyGrudgeOf(parms.faction) != null ? base.SelectionWeight(parms) : 0f;
        }

        public override IEnumerable<RaidStrategyDef> StrategiesFor(IncidentParms parms)
        {
            IEnumerable<RaidStrategyDef> strategies = base.StrategiesFor(parms);
            bool serious = GrudgeTracker.Current?.ReadyGrudgeOf(parms.faction)?.Severity >= seriousSeverity;
            return serious && seriousStrategies != null ? strategies.Concat(seriousStrategies) : strategies;
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            Grudge grudge = GrudgeTracker.Current?.ReadyGrudgeOf(parms.faction);
            if (grudge == null)
            {
                return null;
            }
            return new RaidPlan_Retaliate
            {
                goal = def,
                faction = parms.faction,
                grievances = grudge.grievances.ToList(),
                wanted = Mathf.Clamp(grudge.Severity, damageRange.min, damageRange.max),
                maxLosses = lossesBeforeLeaving.Evaluate(grudge.Severity),
                patienceTicks = ticksBeforeGivingUp.RandomInRange
            };
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (lossesBeforeLeaving == null)
            {
                yield return "lossesBeforeLeaving is missing";
            }
        }
    }
}
