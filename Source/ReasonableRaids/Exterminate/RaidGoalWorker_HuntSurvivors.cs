using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.Exterminate
{
    /// <summary>A small group that comes to finish what an earlier raid started. Never picked for ordinary raids.</summary>
    public class RaidGoalWorker_HuntSurvivors : RaidGoalWorker
    {
        /// <summary>The first one that exists is used, because some of them come from a DLC.</summary>
        public List<PawnKindDef> hunterKinds = new List<PawnKindDef>();

        /// <summary>
        /// How strong the group is for each survivor. It doesn't depend on wealth, because a colony that was just beaten can
        /// still be worth a lot.
        /// </summary>
        public float combatPowerPerSurvivor = 30f;

        /// <summary>How long it takes them to arrive, counted from the moment the first raid moves on.</summary>
        public IntRange ticksBeforeHunt = new IntRange(120000, 240000);

        /// <summary>How long they keep searching, counted from the moment they attack.</summary>
        public IntRange ticksToSearch = new IntRange(15000, 20000);

        public override RaidPlan TryMakePlan(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            int survivors = SurvivorHuntUtility.Survivors(map).Count();
            PawnKindDef kind = hunterKinds.FirstOrDefault();
            if (survivors == 0 || kind == null)
            {
                return null;
            }
            parms.pawnKind = kind;
            parms.pawnCount = Mathf.Max(1, Mathf.RoundToInt(survivors * combatPowerPerSurvivor / kind.combatPower));
            parms.points = parms.pawnCount * kind.combatPower;
            // Mechanoids normally never use this one, so it has to be set here
            parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn.Worker.CanUseWith(parms) ? PawnsArrivalModeDefOf.EdgeWalkIn : PawnsArrivalModeDefOf.EdgeDrop;
            return new RaidPlan_HuntSurvivors { goal = def, faction = parms.faction, searchTicks = ticksToSearch.RandomInRange };
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (hunterKinds.NullOrEmpty())
            {
                yield return "hunterKinds is empty";
            }
        }
    }
}
