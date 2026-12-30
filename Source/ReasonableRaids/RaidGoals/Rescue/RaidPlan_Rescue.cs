using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Rokk.ReasonableRaids.Escape;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Rescue
{
    public class RaidPlan_Rescue : RaidPlan_Targeted
    {
        /// <summary>Everyone of theirs who is or was a prisoner or slave. Includes raiders who are captured during the raid.</summary>
        public List<Pawn> people = new List<Pawn>();

        public RaidGoalWorker_Rescue Worker => (RaidGoalWorker_Rescue)goal.worker;

        protected override DutyDef Duty => RescueDefOf.RR_Rescue;

        public override PawnDuty MakeDutyFor(Pawn pawn)
        {
            // Freed people don't stay to fight
            return people.Contains(pawn) ? LordToil_LeaveInOrder.MakeLeaveDuty(LeaveDuty) : base.MakeDutyFor(pawn);
        }

        public override void Update(Map map, List<Lord> lords)
        {
            // Someone who couldn't walk when they were freed may have recovered since then, for example while being carried
            foreach (Pawn person in people.Where(person => person.Spawned && !person.Downed && person.GetLord() == null
                && IsStillTheirs(person) && !person.IsPrisonerOfColony && !person.IsSlaveOfColony).ToList())
            {
                SendHome(person, lords[0]);
            }
            base.Update(map, lords);
        }

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            people = people.Concat(Worker.AllTargets(map, faction).Cast<Pawn>()).Where(IsStillTheirs).Distinct().ToList();
            int free = people.Count(person => IsFree(person, map));
            bool done = free > 0 && !people.Any(person => NeedsHelp(person, map));
            return done ? wanted : Mathf.Min(free, wanted - 1f);
        }

        protected override bool CanFinishWithoutTargets(Map map)
        {
            // Someone still has to be carried out
            return people.Any(person => NeedsHelp(person, map) && !RaidGoalWorker_Rescue.IsHeld(person));
        }

        protected override bool CanContribute(Pawn pawn)
        {
            return CarryUtility.CanCarryOff(pawn) && !people.Contains(pawn);
        }

        private bool IsStillTheirs(Pawn person)
        {
            return person != null && !person.Dead && !person.Destroyed && RaidGoalWorker_Rescue.OriginalFactionOf(person) == faction;
        }

        /// <summary>Whether this person is on the map, but can't leave it without the raiders' help.</summary>
        private bool NeedsHelp(Pawn person, Map map)
        {
            if (!IsStillTheirs(person) || person.MapHeld != map || person.guest?.Released == true)
            {
                return false;
            }
            if (person.Spawned)
            {
                return RaidGoalWorker_Rescue.IsHeld(person) || person.Downed;
            }
            return !(person.ParentHolder is Building_RaiderShuttle)
                && !(person.ParentHolder is Pawn_CarryTracker carrier && carrier.pawn.Faction == faction);
        }

        private bool IsFree(Pawn person, Map map)
        {
            return !NeedsHelp(person, map) && (!RaidGoalWorker_Rescue.IsHeld(person) || HasEscaped(person));
        }

        // The game still sees people who escaped by themselves as prisoners. People who are traveling with the colonists
        // really are, but the raiders can't help them.
        private static bool HasEscaped(Pawn person)
        {
            return person.IsWorldPawn() && !person.IsCaravanMember() && !PawnUtility.IsTravelingInTransportPodWorldObject(person);
        }

        /// <summary>Freed people who can't walk, and who nobody is carrying yet.</summary>
        public IEnumerable<Pawn> PeopleToCarry(Map map)
        {
            return people.Where(person => person.Spawned && person.Downed && !RaidGoalWorker_Rescue.IsHeld(person) && NeedsHelp(person, map));
        }

        public void Free(Pawn person, Lord lord)
        {
            // They may already be breaking out by themselves
            person.GetLord()?.Notify_PawnLost(person, PawnLostCondition.ForcedToJoinOtherLord);
            if (person.IsSlaveOfColony)
            {
                // This also ends their slavery
                person.SetFaction(person.SlaveFaction);
            }
            else
            {
                person.guest.SetGuestStatus(null);
            }
            if (!people.Contains(person))
            {
                people.Add(person);
            }
            if (!person.Downed)
            {
                SendHome(person, lord);
            }
        }

        private static void SendHome(Pawn person, Lord lord)
        {
            lord.AddPawn(person);
            person.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            // Freed people were never part of the raid's strength
            if (!people.Contains(pawn))
            {
                base.Notify_PawnLost(pawn, condition);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                people.RemoveAll(person => !IsStillTheirs(person));
            }
            Scribe_Collections.Look(ref people, "people", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                people ??= new List<Pawn>();
                people.RemoveAll(person => person == null);
            }
        }

        public override string ToString()
        {
            return base.ToString() + $", people {people.Count}, still held {people.Count(person => person.Spawned && RaidGoalWorker_Rescue.IsHeld(person))}";
        }
    }
}
