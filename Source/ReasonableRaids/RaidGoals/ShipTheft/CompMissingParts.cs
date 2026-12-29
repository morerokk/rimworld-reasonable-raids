using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTheft
{
    /// <summary>Remembers what raiders took out of a building. It can't start up until colonists have replaced that.</summary>
    public class CompMissingParts : ThingComp
    {
        private ThingDef partDef;
        private int count;

        public bool AnyMissing => partDef != null && count > 0;
        public int Count => count;
        public string MissingLabel => GenLabel.ThingLabel(partDef, null, count);

        public void Remove(ThingDef removedDef, int removedCount)
        {
            // Raiders can only get to it while it's starting up, so nothing else can be missing yet
            partDef = removedDef;
            count = removedCount;
        }

        /// <summary>Uses up as many of these as are needed.</summary>
        public void Replace(Thing newParts)
        {
            int used = System.Math.Min(count, newParts.stackCount);
            count -= used;
            newParts.SplitOff(used).Destroy();
        }

        public override string CompInspectStringExtra()
        {
            return AnyMissing ? "ReasonableRaids.ShipTheft.MissingParts".Translate(MissingLabel).Resolve() : null;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (!AnyMissing)
            {
                yield break;
            }
            string label = "ReasonableRaids.ShipTheft.ReplaceParts".Translate(MissingLabel);
            string problem = selPawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction) ? "ReasonableRaids.ShipTheft.CantConstruct".Translate().Resolve()
                : !selPawn.CanReach(parent, PathEndMode.Touch, Danger.Deadly) ? "NoPath".Translate().Resolve()
                : FindParts(selPawn) == null ? "ReasonableRaids.ShipTheft.NoParts".Translate(partDef.label).Resolve()
                : null;
            if (problem != null)
            {
                yield return new FloatMenuOption(label + ": " + problem.CapitalizeFirst(), null);
                yield break;
            }
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
            {
                if (FindParts(selPawn) is Thing found)
                {
                    Job job = JobMaker.MakeJob(ShipTheftDefOf.RR_ReplaceReactorParts, parent, found);
                    job.count = System.Math.Min(count, found.stackCount);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }
            }), selPawn, parent);
        }

        public Thing FindParts(Pawn pawn)
        {
            return GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(partDef), PathEndMode.ClosestTouch, TraverseParms.For(pawn),
                validator: thing => !thing.IsForbidden(pawn) && pawn.CanReserve(thing));
        }

        public override void PostExposeData()
        {
            Scribe_Defs.Look(ref partDef, "missingPartDef");
            Scribe_Values.Look(ref count, "missingPartCount", 0);
        }

        /// <summary>The missing parts of any building in this ship, or null if it's complete.</summary>
        public static CompMissingParts FindIn(Building ship)
        {
            return ShipUtility.ShipBuildingsAttachedTo(ship).Select(part => part.GetComp<CompMissingParts>()).FirstOrDefault(comp => comp != null && comp.AnyMissing);
        }
    }

    /// <summary>Carries new parts to the reactor and installs them. Done by colonists.</summary>
    public class JobDriver_ReplaceReactorParts : JobDriver
    {
        private const int WorkTicks = 1000;

        private CompMissingParts MissingParts => TargetThingA.TryGetComp<CompMissingParts>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetThingA, job, errorOnFailed: errorOnFailed)
                && pawn.Reserve(TargetThingB, job, stackCount: job.count, errorOnFailed: errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => !MissingParts.AnyMissing);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(WorkTicks, TargetIndex.A)
                .WithProgressBarToilDelay(TargetIndex.A)
                .WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
            yield return Toils_General.Do(() =>
            {
                MissingParts.Replace(pawn.carryTracker.CarriedThing);
                // The rest may be in another stack
                if (MissingParts.AnyMissing && MissingParts.FindParts(pawn) is Thing more)
                {
                    Job next = JobMaker.MakeJob(job.def, TargetThingA, more);
                    next.count = System.Math.Min(MissingParts.Count, more.stackCount);
                    pawn.jobs.jobQueue.EnqueueFirst(next, JobTag.Misc);
                }
            });
        }
    }
}
