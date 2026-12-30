using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>They want captives. Amounts are in people.</summary>
    public class RaidGoalWorker_Abduct : RaidGoalWorker_Targeted
    {
        /// <summary>The raiders never want more captives than this.</summary>
        public int maxCaptives = 10;

        public override float AmountOf(Thing thing)
        {
            return 1f;
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToString("F0");
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            // The same people that vanilla raiders kidnap, except that they don't have to be downed yet
            return thing is Pawn pawn
                && pawn.Spawned
                && !pawn.Dead
                && pawn.RaceProps.Humanlike
                && pawn.Faction == Faction.OfPlayer
                && !pawn.IsSubhuman;
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Abduct();
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            int affordable = Mathf.Min(Mathf.RoundToInt(points * amountPerPoint), Mathf.FloorToInt(colonyAmount * maxColonyFraction));
            return Mathf.Clamp(affordable, 1, maxCaptives);
        }

        public static bool IsCarryingCaptive(Pawn pawn)
        {
            // Some mods also make raiders use this job to carry their own people home
            return pawn.CurJobDef == JobDefOf.Kidnap && pawn.carryTracker?.CarriedThing is Pawn carried && carried.Faction != pawn.Faction;
        }
    }
}
