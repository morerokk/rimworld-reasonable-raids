using System.Collections.Generic;
using System.Linq;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals.Smash
{
    public class RaidPlan_Smash : RaidPlan_Targeted
    {
        /// <summary>Everything that still has to be destroyed, as of the last check.</summary>
        public List<Thing> pieces = new List<Thing>();
        public float smashed;

        public RaidGoalWorker_Smash Worker => (RaidGoalWorker_Smash)goal.worker;

        protected override DutyDef Duty => SmashDefOf.RR_Smash;

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            CountSmashedPieces();
            pieces = Worker.AllPieces(map, faction);
            return smashed;
        }

        // It doesn't matter who destroyed it. If the colonists do it themselves, that's fine with the raiders.
        private void CountSmashedPieces()
        {
            smashed += pieces.Where(piece => piece != null && piece.Destroyed).Sum(Worker.AmountOf);
            pieces.RemoveAll(piece => piece == null || piece.Destroyed);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // References to destroyed things can't be saved
                CountSmashedPieces();
            }
            Scribe_Values.Look(ref smashed, "smashed", 0f);
            Scribe_Collections.Look(ref pieces, "pieces", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                pieces ??= new List<Thing>();
            }
        }

        public override string ToString()
        {
            return base.ToString() + $", smashed {smashed:F0}";
        }
    }
}
