using System.Collections.Generic;
using System.Linq;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Plunder
{
    public class RaidPlan_Plunder : RaidPlan_Targeted
    {
        /// <summary>How much loot has left the map.</summary>
        public float secured;

        public RaidGoalWorker_Plunder Worker => (RaidGoalWorker_Plunder)goal.worker;

        protected override DutyDef Duty => PlunderDefOf.RR_Plunder;

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            return secured + lords.Sum(lord => lord.ownedPawns.Sum(Worker.CarriedAmount));
        }

        public override string GetMissingLabel(Map map)
        {
            return Worker.FormatAmount(AmountMissing(map));
        }

        public override bool TryMakeOffer(Pawn negotiator, out List<ThingCount> offer)
        {
            return Worker.TryMakeOffer(negotiator, AmountMissing(negotiator.Map), out offer);
        }

        private float AmountMissing(Map map)
        {
            return wanted - GetProgress(map, LordsOn(map));
        }

        protected override bool CanContribute(Pawn pawn)
        {
            return CarryUtility.CanCarryOff(pawn);
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            base.Notify_PawnLost(pawn, condition);
            if (condition == PawnLostCondition.ExitedMap)
            {
                secured += Worker.CarriedAmount(pawn);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref secured, "secured", 0f);
        }

        public override string ToString()
        {
            return base.ToString() + $", secured {secured:F0}";
        }
    }
}
