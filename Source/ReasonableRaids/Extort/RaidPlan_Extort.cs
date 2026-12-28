using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Negotiation;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Extort
{
    /// <summary>
    /// The raiders wait in peace until they're paid. If that doesn't happen, they continue with whatever their vanilla
    /// strategy is, but they can still be paid off after that.
    /// </summary>
    public class RaidPlan_Extort : RaidPlan
    {
        public ThingDef demandedDef;
        public int demandedCount;
        public int timeToPay;
        public int deadlineTick;

        protected override string LetterDetail => DemandLabel;

        protected override string LetterTimeLimit => timeToPay.ToStringTicksToPeriod();

        private string DemandLabel => GenLabel.ThingLabel(demandedDef, null, demandedCount);

        public override bool AttacksWhenRefused => true;

        public override string GetMissingLabel(Map map)
        {
            return DemandLabel;
        }

        public override bool TryMakeOffer(Pawn negotiator, out List<ThingCount> offer)
        {
            return NegotiationUtility.TryPickFromStockpiles(negotiator, negotiator.Map.listerThings.ThingsOfDef(demandedDef), thing => thing.stackCount, demandedCount, out offer);
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            if (!TryAddPeacefulStart(graph))
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because there's no moment to wait for payment.");
                return;
            }

            List<LordToil> fromAnywhere = graph.lordToils.Where(toil => !(toil is LordToil_ExitMap)).ToList();
            LordToil leaveInPeace = new LordToil_LeaveInOrder(inPeace: true) { useAvoidGrid = true };
            graph.AddToil(leaveInPeace);
            RaidGraphUtility.AddLeaveTransition(this, graph, fromAnywhere[0], leaveInPeace, RaidOutcome.PaidOff, goal.paidOffMessage).AddSources(fromAnywhere.Skip(1));
        }

        private bool TryAddPeacefulStart(StateGraph graph)
        {
            LordToil start = graph.StartingToil;
            if (start is LordToil_Stage)
            {
                LordToil prepare = new LordToil_PrepareInPeace(start.FlagLoc);
                RaidGraphUtility.ReplaceToil(graph, start, prepare);
                Transition attack = graph.transitions.Find(transition => transition.sources.Contains(prepare) && transition.triggers.Any(trigger => trigger is Trigger_TicksPassed));
                // These raiders have a deadline of their own
                attack.triggers.RemoveAll(trigger => trigger is Trigger_TicksPassed);
                RaidGraphUtility.AddTruceOverTransition(this, graph, prepare, attack.target, GetAttackMessage("ReasonableRaids.Extortion.Attacking"));
                return true;
            }
            if (graph.lordToils.Any(toil => toil is LordToil_Siege))
            {
                // Sieges start by going to the siege spot. The supplies only arrive once they're there.
                LordToil prepare = new LordToil_PrepareInPeace(start.FlagLoc);
                graph.StartingToil = prepare;
                graph.transitions.Find(transition => transition.sources.Contains(start) && transition.triggers.Any(trigger => trigger is Trigger_BecameNonHostileToPlayer))?.AddSource(prepare);
                RaidGraphUtility.AddTruceOverTransition(this, graph, prepare, start, GetAttackMessage("ReasonableRaids.Extortion.Besieging"));
                return true;
            }
            return false;
        }

        private string GetAttackMessage(string key)
        {
            return key.Translate(faction.def.pawnsPlural, faction.Name).Resolve().CapitalizeFirst();
        }

        protected override void UpdateProgress(Map map, List<Lord> lords)
        {
            if (Find.TickManager.TicksGame >= deadlineTick)
            {
                truceOver = true;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref demandedDef, "demandedDef");
            Scribe_Values.Look(ref demandedCount, "demandedCount", 0);
            Scribe_Values.Look(ref timeToPay, "timeToPay", 0);
            Scribe_Values.Look(ref deadlineTick, "deadlineTick", 0);
        }

        public override string ToString()
        {
            return base.ToString() + $", demands {DemandLabel}, truce over {truceOver}, {deadlineTick - Find.TickManager.TicksGame} ticks left";
        }
    }
}
