using RimWorld;
using Rokk.ReasonableRaids.RaidGoals.Abduct;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Turncoat
{
    /// <summary>
    /// Carries the turncoat off the map once they're down. If they might bleed to death on the way, they're patched up first.
    /// </summary>
    public class JobGiver_GrabTurncoat : ThinkNode_JobGiver
    {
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
            return CaptiveUtility.MakeCarryOffJob(pawn, person, exit);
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
