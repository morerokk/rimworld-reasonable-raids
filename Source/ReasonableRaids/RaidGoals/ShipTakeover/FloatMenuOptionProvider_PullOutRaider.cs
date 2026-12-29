using RimWorld;
using Verse;
using Verse.AI;

namespace Rokk.ReasonableRaids.RaidGoals.ShipTakeover
{
    /// <summary>Lets colonists get raiders out of the ship before it takes off. The game finds this class by itself.</summary>
    public class FloatMenuOptionProvider_PullOutRaider : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool RequiresManipulation => true;

        protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
        {
            if (!(clickedThing is Building_CryptosleepCasket casket) || !casket.def.building.shipPart || !ShipTakeoverUtility.IsRaiderInside(casket))
            {
                return null;
            }
            Pawn colonist = context.FirstSelectedPawn;
            string label = "ReasonableRaids.ShipTakeover.PullOut".Translate(casket.ContainedThing.LabelShort);
            if (!colonist.CanReach(casket, PathEndMode.InteractionCell, Danger.Deadly))
            {
                return new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
            }
            return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
            {
                Job job = ShipTakeoverUtility.MakeOpenJob(casket);
                job.playerForced = true;
                colonist.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }, MenuOptionPriority.High), colonist, casket);
        }
    }
}
