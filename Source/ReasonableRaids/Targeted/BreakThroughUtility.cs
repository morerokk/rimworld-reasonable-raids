using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.Targeted
{
    public static class BreakThroughUtility
    {
        private const int CheckOverrideInterval = 500;

        /// <summary>
        /// For raiders who don't take shortcuts. They'd rather walk hundreds of cells than break a wall, but don't mind doors.
        /// Costs of 10000 and up would make walls impossible to break, so hitpoints can't add to it.
        /// </summary>
        private static readonly PathFinderCostTuning avoidWalls = new PathFinderCostTuning(6000, 0f, 0, 50, 0f, 70, 300, 0);

        /// <summary>Makes a job to break the first thing on the way there, or returns null if nothing is in the way.</summary>
        public static Job TryMakeBreakThroughJob(Pawn pawn, IntVec3 destination)
        {
            // In space, every hole in a wall lets the air out
            bool allowShortcuts = Core.Settings.AllowsShortcutsFor(pawn) && !EscapeUtility.NeedsShuttle(pawn.Map);
            PathFinderCostTuning? tuning = allowShortcuts ? (PathFinderCostTuning?)null : avoidWalls;
            Thing blocker = FindFirstBlocker(pawn, destination, tuning, out IntVec3 cellBefore);
            if (tuning == null && blocker?.def.building?.shipPart == true && pawn.RaceProps.Humanlike)
            {
                // Nobody who wants to leave this planet would hack their way through a ship
                blocker = FindFirstBlocker(pawn, destination, avoidWalls, out cellBefore);
            }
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

        private static Thing FindFirstBlocker(Pawn pawn, IntVec3 destination, PathFinderCostTuning? tuning, out IntVec3 cellBefore)
        {
            using PawnPath path = pawn.Map.pathFinder.FindPathNow(pawn.Position, destination, TraverseParms.For(pawn, Danger.Deadly, TraverseMode.PassAllDestroyableThings), tuning);
            return path.FirstBlockingBuilding(out cellBefore, pawn);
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
