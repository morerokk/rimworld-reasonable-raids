using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Negotiation
{
    /// <summary>Walks up to a raider and asks the player whether to pay. Raiders don't attack anyone who's doing this.</summary>
    public class JobDriver_OfferPayment : JobDriver
    {
        private Pawn Raider => (Pawn)TargetThingA;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => NegotiationUtility.PayablePlanOf(Raider) == null);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(OpenDialog);
        }

        private void OpenDialog()
        {
            RaidPlan plan = NegotiationUtility.PayablePlanOf(Raider);
            if (!plan.TryMakeOffer(pawn, out List<ThingCount> payment))
            {
                Messages.Message("ReasonableRaids.OfferPayment.NotEnoughAnymore".Translate(plan.faction.def.pawnsPlural).CapitalizeFirst(), pawn, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            DiaNode node = new DiaNode("ReasonableRaids.OfferPayment.Text".Translate(plan.faction.def.pawnsPlural, plan.faction.NameColored, GenLabel.ThingsLabel(payment)).CapitalizeFirst());
            node.options.Add(new DiaOption("ReasonableRaids.OfferPayment.Accept".Translate())
            {
                action = () => NegotiationUtility.PayOff(plan, payment),
                resolveTree = true
            });
            node.options.Add(new DiaOption("ReasonableRaids.OfferPayment.NotNow".Translate()) { resolveTree = true });
            if (plan.AttacksWhenRefused && !plan.truceOver)
            {
                node.options.Add(new DiaOption("ReasonableRaids.OfferPayment.Refuse".Translate())
                {
                    action = () => plan.truceOver = true,
                    resolveTree = true
                });
            }
            Find.WindowStack.Add(new Dialog_NodeTreeWithFactionInfo(node, plan.faction, delayInteractivity: true, title: plan.faction.Name));
        }
    }
}
