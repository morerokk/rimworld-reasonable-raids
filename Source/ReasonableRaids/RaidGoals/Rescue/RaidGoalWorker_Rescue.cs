using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Rescue
{
    /// <summary>They want their own people back, whether those are prisoners or slaves. Amounts are in people.</summary>
    public class RaidGoalWorker_Rescue : RaidGoalWorker_Targeted
    {
        public override float AmountOf(Thing thing)
        {
            return 1f;
        }

        public override string FormatAmount(float amount)
        {
            return amount.ToString("F0");
        }

        public override bool IsTarget(Thing thing, Faction raiders)
        {
            return thing is Pawn pawn
                && pawn.Spawned
                && !pawn.Dead
                && OriginalFactionOf(pawn) == raiders
                && IsHeld(pawn);
        }

        public static bool IsHeld(Pawn pawn)
        {
            return (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony) && !pawn.guest.Released;
        }

        /// <summary>Slaves belong to the player's faction, but the game remembers where they came from.</summary>
        public static Faction OriginalFactionOf(Pawn pawn)
        {
            return pawn.IsSlaveOfColony ? pawn.SlaveFaction : pawn.Faction;
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return map.mapPawns.PrisonersOfColonySpawned.Concat(map.mapPawns.SlavesOfColonySpawned);
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Rescue { people = AllTargets(map, raiders).Cast<Pawn>().ToList() };
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            // Nobody gets left behind
            return colonyAmount;
        }
    }
}
