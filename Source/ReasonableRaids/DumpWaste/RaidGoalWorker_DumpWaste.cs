using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.DumpWaste
{
    /// <summary>They have toxic waste to get rid of. If they leave it next to someone else's base, it's not their problem anymore.</summary>
    public class RaidGoalWorker_DumpWaste : RaidGoalWorker
    {
        /// <summary>How many wastepacks they bring per raid point.</summary>
        public float packsPerPoint = 0.03f;
        public IntRange packRange = new IntRange(10, 60);

        /// <summary>People who like pollution. Factions that mostly consist of them would never give their waste away.</summary>
        public List<XenotypeDef> wasteLovers = new List<XenotypeDef>();

        /// <summary>They leave once this part of the raid is dead, downed or captured.</summary>
        public FloatRange lossesBeforeLeaving = new FloatRange(0.3f, 0.4f);

        /// <summary>How long they keep trying, counted from their arrival.</summary>
        public IntRange ticksBeforeGivingUp = new IntRange(20000, 27500);

        public override float SelectionWeight(IncidentParms parms)
        {
            return IsWasteLover(parms.faction) ? 0f : base.SelectionWeight(parms);
        }

        private bool IsWasteLover(Faction faction)
        {
            XenotypeSet xenotypes = faction.def.xenotypeSet;
            float chance = 0f;
            for (int i = 0; xenotypes != null && i < xenotypes.Count; i++)
            {
                if (wasteLovers.Contains(xenotypes[i].xenotype))
                {
                    chance += xenotypes[i].chance;
                }
            }
            return chance >= 0.5f;
        }

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            // They always come on foot, so there's time to stop them before they get to the base
            PawnsArrivalModeDef walkIn = PawnsArrivalModeDefOf.EdgeWalkIn;
            if ((parms.raidArrivalMode ?? walkIn) != walkIn || !walkIn.Worker.CanUseWith(parms))
            {
                return null;
            }
            parms.raidArrivalMode = walkIn;
            return new RaidPlan_DumpWaste
            {
                goal = def,
                faction = parms.faction,
                packsTotal = Mathf.Clamp(Mathf.RoundToInt(parms.points * packsPerPoint), packRange.min, packRange.max),
                maxLosses = lossesBeforeLeaving.RandomInRange,
                giveUpTick = Find.TickManager.TicksGame + ticksBeforeGivingUp.RandomInRange
            };
        }
    }
}
