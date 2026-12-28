using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Retaliate
{
    /// <summary>
    /// The raiders fight the way their vanilla strategy does, but don't steal or kidnap. They leave once they've done enough
    /// damage to feel even.
    /// </summary>
    public class RaidPlan_Retaliate : RaidPlan
    {
        /// <summary>What this raid is for. The faction doesn't hold these against you anymore while the raid is going on.</summary>
        public List<Grievance> grievances = new List<Grievance>();
        /// <summary>The part of the colony that the raiders want to destroy.</summary>
        public float wanted;
        public float maxLosses;
        public int patienceTicks;
        private int attackedInTick = -1;

        private float damageAtStart;
        private float colonyHealth;
        private List<int> downedBefore = new List<int>();
        private List<int> downed = new List<int>();
        private List<int> killed = new List<int>();
        private int startTick;

        private RaidGoalWorker_Retaliate Worker => (RaidGoalWorker_Retaliate)goal.worker;

        protected override string LetterDetail => grievances.MaxBy(grievance => grievance.Severity).DeedText;

        protected override string LetterExtraDetail => wanted.ToStringPercent("F0");

        public override void Notify_RaidStarted(Map map)
        {
            GrudgeTracker.Current.Remove(faction);
            startTick = Find.TickManager.TicksGame;
            damageAtStart = map.damageWatcher.DamageTakenEver;
            colonyHealth = Mathf.Max(map.wealthWatcher.HealthTotal, Worker.minColonyHealth);
            downedBefore = map.mapPawns.FreeColonistsSpawned.Where(colonist => colonist.Downed).Select(colonist => colonist.thingIDNumber).ToList();
        }

        public override void Notify_RaidOver()
        {
            if (outcome != RaidOutcome.Satisfied)
            {
                GrudgeTracker.Current.Return(faction, grievances, Worker.remainingGrudge);
            }
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            graph.transitions.RemoveAll(IsVanillaReasonToStop);

            List<LordToil> assaults = graph.lordToils.Where(IsAssault).ToList();
            List<LordToil> others = graph.lordToils.Where(toil => !IsAssault(toil) && !(toil is LordToil_ExitMap)).ToList();
            if (assaults.Count == 0)
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because it never assaults the colony.");
                return;
            }

            LordToil leave = new LordToil_LeaveInOrder { useAvoidGrid = true };
            graph.AddToil(leave);
            // Mortars can do enough damage before anyone attacks
            RaidGraphUtility.AddLeaveTransition(this, graph, assaults[0], leave, RaidOutcome.Satisfied, goal.satisfiedMessage).AddSources(assaults.Skip(1).Concat(others));
            RaidGraphUtility.AddLeaveTransition(this, graph, assaults[0], leave, RaidOutcome.TooManyLosses, goal.lossesMessage).AddSources(assaults.Skip(1));
            RaidGraphUtility.AddLeaveTransition(this, graph, assaults[0], leave, RaidOutcome.GaveUp, goal.gaveUpMessage).AddSources(assaults.Skip(1));
        }

        private static bool IsAssault(LordToil toil)
        {
            return toil is LordToil_AssaultColony || toil is LordToil_AssaultColonySappers || toil is LordToil_AssaultColonyBreaching;
        }

        // Making peace still ends the raid
        private static bool IsVanillaReasonToStop(Transition transition)
        {
            return transition.sources.Any(IsAssault)
                && transition.triggers.Any(trigger => trigger is Trigger_FractionColonyDamageTaken
                    || trigger is Trigger_KidnapVictimPresent
                    || trigger is Trigger_HighValueThingsAround
                    || (trigger is Trigger_TicksPassed && transition.target is LordToil_ExitMap));
        }

        protected override void UpdateProgress(Map map, List<Lord> lords)
        {
            CountHarmedColonists(map);
            if (attackedInTick < 0 && lords.Any(lord => IsAssault(lord.CurLordToil)))
            {
                attackedInTick = Find.TickManager.TicksGame;
            }

            if (DamageDone(map) >= wanted)
            {
                outcome = RaidOutcome.Satisfied;
            }
            else if (attackedInTick < 0)
            {
                // Still preparing or besieging. Vanilla makes them attack early if they take losses.
            }
            else if (pawnsLost >= pawnsTotal * maxLosses)
            {
                outcome = RaidOutcome.TooManyLosses;
            }
            else if (Find.TickManager.TicksGame > attackedInTick + patienceTicks)
            {
                outcome = RaidOutcome.GaveUp;
            }
        }

        /// <summary>How much the colony has suffered since the raid started, as a part of the whole colony.</summary>
        public float DamageDone(Map map)
        {
            return (map.damageWatcher.DamageTakenEver - damageAtStart) / colonyHealth
                + killed.Count * Worker.damagePerKilled
                + downed.Count(id => !killed.Contains(id)) * Worker.damagePerDowned;
        }

        private void CountHarmedColonists(Map map)
        {
            foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
            {
                int id = colonist.thingIDNumber;
                if (colonist.Downed && !downedBefore.Contains(id) && !downed.Contains(id))
                {
                    downed.Add(id);
                }
            }
            foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
            {
                if (thing is Corpse corpse
                    && corpse.timeOfDeath >= startTick
                    && corpse.InnerPawn is Pawn pawn
                    && pawn.RaceProps.Humanlike
                    && pawn.Faction == Faction.OfPlayer
                    && !killed.Contains(pawn.thingIDNumber))
                {
                    killed.Add(pawn.thingIDNumber);
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref grievances, "grievances", LookMode.Deep);
            Scribe_Values.Look(ref wanted, "wanted", 0f);
            Scribe_Values.Look(ref maxLosses, "maxLosses", 0f);
            Scribe_Values.Look(ref patienceTicks, "patienceTicks", 0);
            Scribe_Values.Look(ref attackedInTick, "attackedInTick", -1);
            Scribe_Values.Look(ref damageAtStart, "damageAtStart", 0f);
            Scribe_Values.Look(ref colonyHealth, "colonyHealth", 1f);
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Collections.Look(ref downedBefore, "downedBefore", LookMode.Value);
            Scribe_Collections.Look(ref downed, "downed", LookMode.Value);
            Scribe_Collections.Look(ref killed, "killed", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                grievances ??= new List<Grievance>();
                grievances.RemoveAll(grievance => grievance?.def == null);
                downedBefore ??= new List<int>();
                downed ??= new List<int>();
                killed ??= new List<int>();
            }
        }

        public override string ToString()
        {
            return base.ToString() + $", loss limit {maxLosses:P0}, wants {wanted:P0} of {colonyHealth:F0}, downed {downed.Count}, killed {killed.Count}, for {grievances.ToStringSafeEnumerable()}";
        }
    }
}
