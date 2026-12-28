using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Turncoat
{
    /// <summary>
    /// Carries the turncoat off the map once they're down. If they might bleed to death on the way, they're patched up first.
    /// </summary>
    public class JobGiver_GrabTurncoat : ThinkNode_JobGiver
    {
        /// <summary>Raiders usually make it off the map well within this time, and can take care of the wounds after that.</summary>
        private const int UsualTicksToGetAway = 3 * GenDate.TicksPerHour;

        /// <summary>How much longer the way out can take than a straight walk with free hands. Carrying someone is slow.</summary>
        private const float DetourFactor = 2.5f;

        protected override Job TryGiveJob(Pawn pawn)
        {
            Pawn person = PersonWantedBy(pawn);
            if (person == null
                || !person.Spawned
                || !person.Downed
                || !CarryUtility.CanCarryOff(pawn)
                || GenAI.InDangerousCombat(pawn)
                || !pawn.CanReserveAndReach(person, PathEndMode.ClosestTouch, Danger.Deadly)
                || !RCellFinder.TryFindBestExitSpot(pawn, out IntVec3 exit))
            {
                return null;
            }
            if (HealthUtility.TicksUntilDeathDueToBloodLoss(person) < TicksToGetAway(pawn, exit) && person.health.HasHediffsNeedingTend())
            {
                return JobMaker.MakeJob(TurncoatDefOf.RR_PatchUpCaptive, person);
            }
            Job job = JobMaker.MakeJob(JobDefOf.Kidnap, person, exit);
            job.count = 1;
            return job;
        }

        // Raiders who are wounded themselves can need a lot longer than usual
        private static float TicksToGetAway(Pawn raider, IntVec3 exit)
        {
            return Mathf.Max(UsualTicksToGetAway, raider.Position.DistanceTo(exit) * raider.TicksPerMoveCardinal * DetourFactor);
        }

        internal static Pawn PersonWantedBy(Pawn raider)
        {
            return raider.GetLord() is Lord lord ? (raider.Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_Turncoat)?.person : null;
        }
    }

    /// <summary>Fights whoever is close, but the turncoat before anyone else.</summary>
    public class JobGiver_FightForTurncoat : JobGiver_AIFightEnemies
    {
        protected override Thing FindAttackTarget(Pawn pawn)
        {
            Pawn person = JobGiver_GrabTurncoat.PersonWantedBy(pawn);
            return person != null
                && person.Spawned
                && !person.Downed
                && !person.IsPsychologicallyInvisible()
                && person.HostileTo(pawn)
                && person.Position.InHorDistOf(pawn.Position, targetAcquireRadius)
                && GenSight.LineOfSightToThing(pawn.Position, person, pawn.Map)
                && pawn.CanReach(person, PathEndMode.Touch, Danger.Deadly)
                    ? person
                    : base.FindAttackTarget(pawn);
        }
    }
}
