using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    public static class BreakThroughUtility
    {
        private const int CheckOverrideInterval = 500;

        /// <summary>Makes a job to break the first thing on the way there, or returns null if nothing is in the way.</summary>
        public static Job TryMakeBreakThroughJob(Pawn pawn, IntVec3 destination)
        {
            using PawnPath path = pawn.Map.pathFinder.FindPathNow(pawn.Position, destination, TraverseParms.For(pawn, Danger.Deadly, TraverseMode.PassAllDestroyableThings));
            Thing blocker = path.FirstBlockingBuilding(out IntVec3 cellBefore, pawn);
            if (blocker == null)
            {
                return null;
            }
            Job job = DigUtility.PassBlockerJob(pawn, blocker, cellBefore, canMineMineables: true, canMineNonMineables: true);
            // Vanilla doesn't check whether raiders can really use their grenades or launcher on it. If not, they'd keep trying.
            return job?.def == JobDefOf.UseVerbOnThing && !CanUseVerbOn(pawn, job.verbToUse, blocker)
                ? MakeDigByHandJob(pawn, blocker, cellBefore)
                : job;
        }

        private static bool CanUseVerbOn(Pawn pawn, Verb verb, Thing target)
        {
            return verb.Available() && CastPositionFinder.TryFindCastPosition(new CastPositionRequest
            {
                caster = pawn,
                target = target,
                verb = verb,
                maxRangeFromTarget = verb.verbProps.range,
                wantCoverFromTarget = false
            }, out _);
        }

        private static Job MakeDigByHandJob(Pawn pawn, Thing blocker, IntVec3 cellBefore)
        {
            Job job;
            if (pawn.CanReserve(blocker))
            {
                job = JobMaker.MakeJob(StatDefOf.MiningSpeed.Worker.IsDisabledFor(pawn) ? JobDefOf.AttackMelee : JobDefOf.Mine, blocker);
                job.ignoreDesignations = true;
            }
            else
            {
                // Someone else is already on it
                job = JobMaker.MakeJob(JobDefOf.Goto, CellFinder.RandomClosewalkCellNear(cellBefore, pawn.Map, 10));
            }
            job.expiryInterval = CheckOverrideInterval;
            job.checkOverrideOnExpire = true;
            return job;
        }
    }
}
