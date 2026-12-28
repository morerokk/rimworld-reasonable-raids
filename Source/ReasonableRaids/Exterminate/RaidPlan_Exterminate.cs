using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>
    /// What both kinds of mechanoid raid have in common. They can't be reasoned with and never run from losses, but they do
    /// have a mission, and leave once it's done.
    /// </summary>
    public abstract class RaidPlan_Exterminate : RaidPlan
    {
        /// <summary>The last time there was someone or something they could still get to. Negative until they attack.</summary>
        protected int lastTargetTick = -1;

        protected abstract DutyDef Duty { get; }

        /// <summary>Everyone and everything they came for, whether they can get there or not.</summary>
        public abstract IEnumerable<Thing> Targets(Map map);

        /// <summary>The closest target that this raider can get to, breaking through walls if necessary.</summary>
        public Thing ClosestTargetFor(Pawn raider)
        {
            return Targets(raider.Map)
                .OrderBy(target => target.Position.DistanceToSquared(raider.Position))
                .FirstOrDefault(target => CanGetTo(raider, target));
        }

        private static bool CanGetTo(Pawn raider, Thing target)
        {
            return raider.CanReach(target, PathEndMode.Touch, Danger.Deadly, mode: TraverseMode.PassAllDestroyableThings);
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            // Breachers keep their own way of attacking
            foreach (LordToil assault in graph.lordToils.Where(toil => toil is LordToil_AssaultColony).ToList())
            {
                RaidGraphUtility.ReplaceToil(graph, assault, new LordToil_Exterminate(Duty) { useAvoidGrid = assault.useAvoidGrid });
            }

            List<LordToil> assaults = graph.lordToils.Where(RaidGraphUtility.IsAssault).ToList();
            if (assaults.Count == 0)
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because it never assaults the colony.");
                return;
            }
            LordToil leave = new LordToil_LeaveInOrder { useAvoidGrid = true };
            graph.AddToil(leave);
            RaidGraphUtility.AddLeaveTransition(this, graph, assaults[0], leave, RaidOutcome.Satisfied, goal.satisfiedMessage).AddSources(assaults.Skip(1));
            RaidGraphUtility.AddLeaveTransition(this, graph, assaults[0], leave, RaidOutcome.GaveUp, goal.gaveUpMessage).AddSources(assaults.Skip(1));
        }

        protected sealed override void UpdateProgress(Map map, List<Lord> lords)
        {
            bool attacking = lords.Any(lord => RaidGraphUtility.IsAssault(lord.CurLordToil));
            if (attacking && lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned).ToList() is List<Pawn> raiders && raiders.Count > 0)
            {
                if (lastTargetTick < 0 || Targets(map).Any(target => raiders.Any(raider => CanGetTo(raider, target))))
                {
                    lastTargetTick = Find.TickManager.TicksGame;
                }
            }
            UpdateProgress(map, attacking);
        }

        /// <param name="attacking">Whether they're done preparing.</param>
        protected abstract void UpdateProgress(Map map, bool attacking);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastTargetTick, "lastTargetTick", -1);
        }
    }
}
