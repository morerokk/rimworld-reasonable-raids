using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Smash
{
    /// <summary>Art and relics are obscene to them.</summary>
    public class RaidGoalWorker_SmashIdols : RaidGoalWorker_Smash
    {
        /// <summary>How many works of art a single relic counts for.</summary>
        public float relicAmount = 5f;

        public override float AmountOf(Thing thing)
        {
            if (thing.IsRelic())
            {
                return relicAmount;
            }
            return IsArt(thing) ? 1f : RelicsIn(thing).Count() * relicAmount;
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing.def.useHitPoints
                && thing.def.destroyable
                && (!(thing is Building) || thing.Faction == Faction.OfPlayer)
                && !thing.Position.Fogged(thing.Map)
                && AmountOf(thing) > 0f;
        }

        public override List<Thing> AllPieces(Map map, Faction raiders)
        {
            // Breaking a reliquary only makes the relic fall out, so the relic itself is what counts. Packed art is counted
            // by what's inside, because the crate no longer knows that once it's destroyed.
            return AllTargets(map, raiders).SelectMany(target => RelicsIn(target).DefaultIfEmpty(target.GetInnerIfMinified())).ToList();
        }

        private static bool IsArt(Thing thing)
        {
            return thing.GetInnerIfMinified().TryGetComp<CompArt>()?.Props.canBeEnjoyedAsArt == true;
        }

        private static IEnumerable<Thing> RelicsIn(Thing thing)
        {
            return thing.TryGetComp<CompRelicContainer>()?.innerContainer.Where(contained => contained.IsRelic()) ?? Enumerable.Empty<Thing>();
        }
    }
}
