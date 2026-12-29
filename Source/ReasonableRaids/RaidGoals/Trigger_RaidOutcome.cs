using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals
{
    /// <summary>Activates once the plan shared by the whole raid reaches an outcome.</summary>
    public class Trigger_RaidOutcome : Trigger
    {
        private readonly RaidPlan plan;
        private readonly RaidOutcome outcome;

        public Trigger_RaidOutcome(RaidPlan plan, RaidOutcome outcome)
        {
            this.plan = plan;
            this.outcome = outcome;
        }

        public override bool ActivateOn(Lord lord, TriggerSignal signal)
        {
            return signal.type == TriggerSignalType.Tick && plan.outcome == outcome;
        }
    }
}
