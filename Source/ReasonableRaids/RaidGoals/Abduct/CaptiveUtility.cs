using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.Abduct
{
    /// <summary>Taking people off the map alive.</summary>
    public static class CaptiveUtility
    {
        /// <summary>Raiders usually make it off the map well within this time, and can take care of the wounds after that.</summary>
        private const int UsualTicksToGetAway = 3 * GenDate.TicksPerHour;

        /// <summary>How much longer the way out can take than a straight walk with free hands. Carrying someone is slow.</summary>
        private const float DetourFactor = 2.5f;

        /// <summary>Carries someone who's down off the map. If they might bleed to death on the way, they're patched up first.</summary>
        public static Job MakeCarryOffJob(Pawn raider, Pawn captive, IntVec3 exit)
        {
            if (HealthUtility.TicksUntilDeathDueToBloodLoss(captive) < TicksToGetAway(raider, exit) && captive.health.HasHediffsNeedingTend())
            {
                return JobMaker.MakeJob(AbductDefOf.RR_PatchUpCaptive, captive);
            }
            Job job = JobMaker.MakeJob(JobDefOf.Kidnap, captive, exit);
            job.count = 1;
            return job;
        }

        // Raiders who are wounded themselves can need a lot longer than usual
        private static float TicksToGetAway(Pawn raider, IntVec3 exit)
        {
            return Mathf.Max(UsualTicksToGetAway, raider.Position.DistanceTo(exit) * raider.TicksPerMoveCardinal * DetourFactor);
        }
    }
}
