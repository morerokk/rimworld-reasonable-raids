using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Negotiation
{
    /// <summary>Lets colonists offer raiders what they came for. The game finds this class by itself.</summary>
    public class FloatMenuOptionProvider_OfferPayment : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            RaidPlan plan = NegotiationUtility.PayablePlanOf(clickedPawn);
            Pawn negotiator = context.FirstSelectedPawn;
            if (plan == null || !negotiator.IsColonistPlayerControlled)
            {
                return null;
            }

            string label = plan.goal.offerLabel.Formatted(plan.GetMissingLabel(negotiator.Map)).CapitalizeFirst();
            if (negotiator.skills.GetSkill(SkillDefOf.Social).TotallyDisabled || !negotiator.health.capacities.CapableOf(PawnCapacityDefOf.Talking))
            {
                return Disabled(label, "ReasonableRaids.OfferPayment.CantTalk".Translate());
            }
            if (!negotiator.CanReach(clickedPawn, PathEndMode.Touch, Danger.Deadly))
            {
                return Disabled(label, "NoPath".Translate());
            }
            if (!plan.TryMakeOffer(negotiator, out _))
            {
                return Disabled(label, "ReasonableRaids.OfferPayment.NotEnough".Translate());
            }
            return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
            {
                Job job = JobMaker.MakeJob(NegotiationDefOf.RR_OfferPayment, clickedPawn);
                job.playerForced = true;
                negotiator.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }, MenuOptionPriority.InitiateSocial, null, clickedPawn), negotiator, clickedPawn);
        }

        private static FloatMenuOption Disabled(string label, string reason)
        {
            return new FloatMenuOption(label + ": " + reason.CapitalizeFirst(), null);
        }
    }
}
