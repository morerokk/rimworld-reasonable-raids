using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.DumpWaste
{
    /// <summary>
    /// The raiders bring toxic waste, drop it just outside the base and leave. They don't attack anyone, unless they're
    /// attacked first.
    /// </summary>
    public class RaidPlan_DumpWaste : RaidPlan
    {
        public int packsTotal;
        public int packsDumped;
        public float maxLosses;
        public int giveUpTick;
        /// <summary>Where they dump it. Invalid until the first raiders are on the ground.</summary>
        public IntVec3 spot = IntVec3.Invalid;

        protected override string LetterDetail => packsTotal.ToString();

        public override bool StartsInPeace => true;

        public override bool IsPossibleFor(List<Pawn> raiders)
        {
            return base.IsPossibleFor(raiders) && raiders.Any(CarryUtility.CanCarryOff);
        }

        public override void Notify_RaidStarted(Map map, List<Pawn> raiders)
        {
            List<Pawn> carriers = raiders.Where(CarryUtility.CanCarryOff).ToList();
            for (int i = 0; i < carriers.Count; i++)
            {
                // Divides them evenly. The first ones carry whatever is left over.
                int count = packsTotal / carriers.Count + (i < packsTotal % carriers.Count ? 1 : 0);
                while (count > 0)
                {
                    Thing packs = ThingMaker.MakeThing(ThingDefOf.Wastepack);
                    packs.stackCount = Mathf.Min(count, packs.def.stackLimit);
                    count -= packs.stackCount;
                    carriers[i].inventory.innerContainer.TryAdd(packs);
                }
            }
        }

        public static IEnumerable<Thing> PacksOf(Pawn raider)
        {
            return raider.inventory?.innerContainer.Where(thing => thing.def == ThingDefOf.Wastepack) ?? Enumerable.Empty<Thing>();
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            List<LordToil> assaults = graph.lordToils.Where(RaidGraphUtility.IsAssault).ToList();
            if (assaults.Count == 0)
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because it never assaults the colony.");
                return;
            }
            LordToil fight = new LordToil_DumpWaste(this, inPeace: false);
            RaidGraphUtility.ReplaceAssaults(graph, assaults, fight);
            LordToil dump = new LordToil_DumpWaste(this, inPeace: true);
            graph.StartingToil = dump;
            graph.transitions.Find(transition => transition.triggers.Any(trigger => trigger is Trigger_BecameNonHostileToPlayer))?.AddSource(dump);
            RaidGraphUtility.AddTruceOverTransition(this, graph, dump, fight, "ReasonableRaids.DumpWaste.Attacking".Translate(faction.def.pawnsPlural, faction.Name).Resolve().CapitalizeFirst());

            LordToil leaveInPeace = new LordToil_LeaveInOrder(inPeace: true);
            graph.AddToil(leaveInPeace);
            RaidGraphUtility.AddLeaveTransition(this, graph, dump, leaveInPeace, RaidOutcome.Satisfied, goal.satisfiedMessage);
            RaidGraphUtility.AddLeaveTransition(this, graph, dump, leaveInPeace, RaidOutcome.GaveUp, goal.gaveUpMessage);
            LordToil leave = new LordToil_LeaveInOrder();
            graph.AddToil(leave);
            RaidGraphUtility.AddLeaveTransition(this, graph, fight, leave, RaidOutcome.Satisfied, goal.satisfiedMessage);
            RaidGraphUtility.AddLeaveTransition(this, graph, fight, leave, RaidOutcome.TooManyLosses, goal.lossesMessage);
            RaidGraphUtility.AddLeaveTransition(this, graph, fight, leave, RaidOutcome.GaveUp, goal.gaveUpMessage);
        }

        protected override void UpdateProgress(Map map, List<Lord> lords)
        {
            List<Pawn> raiders = lords.SelectMany(lord => lord.ownedPawns).ToList();
            if (truceOver && pawnsLost >= pawnsTotal * maxLosses)
            {
                outcome = RaidOutcome.TooManyLosses;
            }
            else if (!raiders.Any(raider => PacksOf(raider).Any()))
            {
                outcome = packsDumped > 0 ? RaidOutcome.Satisfied : RaidOutcome.GaveUp;
            }
            else if (Find.TickManager.TicksGame > giveUpTick)
            {
                outcome = RaidOutcome.GaveUp;
            }
            else if (!spot.IsValid)
            {
                FindSpot(raiders, lords);
            }
        }

        private void FindSpot(List<Pawn> raiders, List<Lord> lords)
        {
            // The first one may be stuck somewhere
            IntVec3 found = IntVec3.Invalid;
            if (raiders.Where(raider => raider.Spawned).Take(3).Any(scout => RCellFinder.TryFindRandomSpotJustOutsideColony(scout, out found)))
            {
                spot = found;
                foreach (Lord lord in lords)
                {
                    lord.CurLordToil.UpdateAllDuties();
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref packsTotal, "packsTotal", 0);
            Scribe_Values.Look(ref packsDumped, "packsDumped", 0);
            Scribe_Values.Look(ref maxLosses, "maxLosses", 0f);
            Scribe_Values.Look(ref giveUpTick, "giveUpTick", 0);
            Scribe_Values.Look(ref spot, "spot", IntVec3.Invalid);
        }

        public override string ToString()
        {
            return base.ToString() + $", loss limit {maxLosses:P0}, dumped {packsDumped}/{packsTotal} at {spot}, truce over {truceOver}";
        }
    }
}
