using RimWorld;
using Rokk.ReasonableRaids.RaidGoals;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Negotiation
{
    /// <summary>
    /// Activates for every group in the raid once the raiders are done waiting. That's when the player harms any of them,
    /// or when the plan says so.
    /// </summary>
    public class Trigger_TruceOver : Trigger
    {
        private readonly RaidPlan plan;
        private readonly Trigger_PawnHarmed harmedByPlayer = new Trigger_PawnHarmed(1f, requireInstigatorWithFaction: true, Faction.OfPlayer);

        public Trigger_TruceOver(RaidPlan plan)
        {
            this.plan = plan;
        }

        public override bool ActivateOn(Lord lord, TriggerSignal signal)
        {
            if (harmedByPlayer.ActivateOn(lord, signal))
            {
                plan.truceOver = true;
            }
            return plan.truceOver;
        }
    }
}
