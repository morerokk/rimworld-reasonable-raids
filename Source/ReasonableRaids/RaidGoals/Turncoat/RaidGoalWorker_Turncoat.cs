using System.Collections.Generic;
using RimWorld;
using Rokk.ReasonableRaids.Targeted;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Turncoat
{
    /// <summary>One of your colonists used to belong to them, and they want them back. Amounts are in people, so always one.</summary>
    public class RaidGoalWorker_Turncoat : RaidGoalWorker_Targeted
    {
        /// <summary>How long someone has to be with you before their old faction comes for them.</summary>
        public int minTicksSinceLeaving = 600000;

        /// <summary>Colonies with fewer people than this are left alone, because losing someone could be the end of them.</summary>
        public int minColonists = 3;

        public Pawn FindTurncoat(Map map, Faction raiders)
        {
            return TurncoatTracker.Current?.FindTurncoatOf(raiders, map, minTicksSinceLeaving);
        }

        public override float SelectionWeight(IncidentParms parms)
        {
            return ((Map)parms.target).mapPawns.FreeColonistsSpawnedCount >= minColonists ? base.SelectionWeight(parms) : 0f;
        }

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
            return thing is Pawn pawn && pawn.Spawned && pawn == FindTurncoat(pawn.Map, raiders);
        }

        protected override IEnumerable<Thing> CandidatesOn(Map map)
        {
            return map.mapPawns.FreeColonistsSpawned;
        }

        protected override float WantedAmount(float points, float colonyAmount)
        {
            return 1f;
        }

        protected override RaidPlan_Targeted NewPlan(Map map, Faction raiders)
        {
            return new RaidPlan_Turncoat { person = FindTurncoat(map, raiders) };
        }
    }
}
