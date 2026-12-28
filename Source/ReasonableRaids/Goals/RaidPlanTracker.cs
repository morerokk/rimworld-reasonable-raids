using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Goals
{
    /// <summary>
    /// Remembers the plans of all raids on a map. Lords are looked up by ID rather than by reference, because the game
    /// rebuilds their graphs while loading, and by then this component has already read its data.
    /// </summary>
    public class RaidPlanTracker : MapComponent
    {
        private const int UpdateInterval = 60;

        private List<RaidPlan> plans = new List<RaidPlan>();
        private static readonly List<Lord> tmpLords = new List<Lord>();

        public RaidPlanTracker(Map map) : base(map)
        {
        }

        public IReadOnlyList<RaidPlan> Plans => plans;

        public void Add(RaidPlan plan)
        {
            plans.Add(plan);
        }

        public RaidPlan PlanFor(Lord lord)
        {
            foreach (RaidPlan plan in plans)
            {
                if (plan.lordIds.Contains(lord.loadID))
                {
                    return plan;
                }
            }
            return null;
        }

        public override void MapComponentTick()
        {
            if (plans.Count == 0 || Find.TickManager.TicksGame % UpdateInterval != 0)
            {
                return;
            }
            for (int i = plans.Count - 1; i >= 0; i--)
            {
                RaidPlan plan = plans[i];
                tmpLords.Clear();
                foreach (Lord lord in map.lordManager.lords)
                {
                    if (plan.lordIds.Contains(lord.loadID))
                    {
                        tmpLords.Add(lord);
                    }
                }
                if (tmpLords.Count == 0)
                {
                    plans.RemoveAt(i);
                }
                else if (plan.outcome == RaidOutcome.InProgress)
                {
                    plan.UpdateProgress(map, tmpLords);
                }
            }
            tmpLords.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref plans, "plans", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                plans ??= new List<RaidPlan>();
                // A goal can go missing when the mod that added it is removed. Those raids fall back to vanilla behaviour.
                plans.RemoveAll(plan => plan?.goal == null || plan.lordIds == null);
            }
        }
    }
}
