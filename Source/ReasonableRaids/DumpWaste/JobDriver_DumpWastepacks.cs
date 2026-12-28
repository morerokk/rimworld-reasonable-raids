using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.DumpWaste
{
    /// <summary>Walks to the cell and drops all wastepacks there.</summary>
    public class JobDriver_DumpWastepacks : JobDriver
    {
        private const int UnpackTicks = 180;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetLocA, job, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            yield return Toils_General.Wait(UnpackTicks).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(Dump);
        }

        private void Dump()
        {
            RaidPlan_DumpWaste plan = pawn.GetLord() is Lord lord ? Map.GetComponent<RaidPlanTracker>()?.PlanFor(lord) as RaidPlan_DumpWaste : null;
            foreach (Thing packs in RaidPlan_DumpWaste.PacksOf(pawn).ToList())
            {
                int count = packs.stackCount;
                if (pawn.inventory.innerContainer.TryDrop(packs, pawn.Position, Map, ThingPlaceMode.Near, out Thing dropped))
                {
                    // Like everything else that raiders leave behind, the player decides what happens to it
                    dropped.SetForbidden(true, warnOnFail: false);
                    if (plan != null)
                    {
                        plan.packsDumped += count;
                    }
                }
            }
        }
    }
}
