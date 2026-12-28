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
    /// strategy is, and the time for talking is over.
    /// </summary>
    public class RaidPlan_Extort : RaidPlan
    {
        public ThingDef demandedDef;
        public int demandedCount;
        public int timeToPay;
        public int deadlineTick;

        protected override string LetterDetail => PaymentLabel;

        protected override string LetterExtraDetail => timeToPay.ToStringTicksToPeriod();

        public override string PaymentLabel => GenLabel.ThingLabel(demandedDef, null, demandedCount);

        public override bool AttacksWhenRefused => true;

        public override bool TryMakeOffer(Pawn negotiator, out List<ThingCount> offer)
        {
            return NegotiationUtility.TryPickFromStockpiles(negotiator, negotiator.Map.listerThings.ThingsOfDef(demandedDef), thing => thing.stackCount, demandedCount, out offer);
        }

        public override void ModifyGraph(Lord lord, StateGraph graph)
        {
            if (!TryAddPeacefulStart(graph, out LordToil prepare))
            {
                Log.Warning($"[Reasonable Raids] Can't use {goal.defName} for {lord.LordJob}, because there's no moment to wait for payment.");
                return;
            }

            LordToil leaveInPeace = new LordToil_LeaveInOrder(inPeace: true) { useAvoidGrid = true };
            graph.AddToil(leaveInPeace);
            RaidGraphUtility.AddLeaveTransition(this, graph, prepare, leaveInPeace, RaidOutcome.PaidOff, goal.paidOffMessage);
        }

        private bool TryAddPeacefulStart(StateGraph graph, out LordToil prepare)
        {
            LordToil start = graph.StartingToil;
            if (start is LordToil_Stage)
            {
                Transition attack = graph.transitions.Find(transition => transition.sources.Contains(start) && transition.triggers.Any(trigger => trigger is Trigger_TicksPassed));
                // These raiders have a deadline of their own
                attack.triggers.RemoveAll(trigger => trigger is Trigger_TicksPassed);
                prepare = new LordToil_PrepareInPeace(start.FlagLoc);
                RaidGraphUtility.ReplaceToil(graph, start, prepare);
                RaidGraphUtility.AddTruceOverTransition(this, graph, prepare, attack.target, GetAttackMessage("ReasonableRaids.Extortion.Attacking"));
                return true;
            }
            if (graph.lordToils.Any(toil => toil is LordToil_Siege))
            {
                // Sieges start by going to the siege spot. The supplies only arrive once they're there.
                prepare = new LordToil_PrepareInPeace(start.FlagLoc);
                graph.StartingToil = prepare;
                graph.transitions.Find(transition => transition.sources.Contains(start) && transition.triggers.Any(trigger => trigger is Trigger_BecameNonHostileToPlayer))?.AddSource(prepare);
                RaidGraphUtility.AddTruceOverTransition(this, graph, prepare, start, GetAttackMessage("ReasonableRaids.Extortion.Besieging"));
                return true;
            }
            prepare = null;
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
            return base.ToString() + $", demands {PaymentLabel}, truce over {truceOver}, {deadlineTick - Find.TickManager.TicksGame} ticks left";
        }
    }
}
