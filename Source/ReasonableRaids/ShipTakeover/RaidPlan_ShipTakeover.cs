using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.ShipTakeover
{
    public enum TakeoverPhase : byte
    {
        /// <summary>On their way to the ship.</summary>
        Seizing,
        /// <summary>Camping at the ship until its reactor is ready.</summary>
        Holding,
        /// <summary>The ship is ready, so everyone tries to get a casket.</summary>
        Boarding
    }

    /// <summary>
    /// The raiders camp at the ship until it's ready to fly, and then get in. The countdown and the takeoff itself belong to
    /// <see cref="ShipTakeoverTracker"/>, because raiders who are asleep in the ship aren't part of the raid anymore.
    /// </summary>
    public class RaidPlan_ShipTakeover : RaidPlan_Targeted
    {
        private const float CampRadius = 20f;
        private const int CheckMealsInterval = 500;

        public TakeoverPhase phase;
        private int nextMealCheckTick;

        private RaidGoalWorker_ShipTakeover Worker => (RaidGoalWorker_ShipTakeover)goal.worker;

        protected override DutyDef Duty => phase == TakeoverPhase.Seizing ? ShipTakeoverDefOf.RR_SeizeShip
            : phase == TakeoverPhase.Holding ? ShipTakeoverDefOf.RR_HoldShip
            : ShipTakeoverDefOf.RR_BoardShip;

        public override bool IsCamping => phase == TakeoverPhase.Holding;

        protected override bool CanContribute(Pawn pawn)
        {
            return pawn.RaceProps.Humanlike;
        }

        // The ship leaves with or without them. Either way, that's decided somewhere else.
        protected override float GetProgress(Map map, List<Lord> lords)
        {
            return 0f;
        }

        public override void Notify_RaidStarted(Map map, List<Pawn> raiders)
        {
            foreach (Pawn raider in raiders.Where(CanContribute))
            {
                int count = Mathf.RoundToInt(Worker.mealsPerRaider.RandomInRange);
                if (count > 0)
                {
                    Thing meals = ThingMaker.MakeThing(ThingDefOf.MealSurvivalPack);
                    meals.stackCount = count;
                    raider.inventory.innerContainer.TryAdd(meals);
                }
            }
        }

        public Building FindShip(Map map)
        {
            return Worker.AllTargets(map, faction).OrderBy(reactor => reactor.Position.DistanceToSquared(spot)).FirstOrDefault() as Building;
        }

        public override void Update(Map map, List<Lord> lords)
        {
            base.Update(map, lords);
            if (outcome != RaidOutcome.InProgress)
            {
                return;
            }
            TakeoverPhase newPhase = GetPhase(map, lords);
            if (newPhase != phase)
            {
                phase = newPhase;
                foreach (Lord lord in lords)
                {
                    lord.CurLordToil.UpdateAllDuties();
                }
            }
            if (phase == TakeoverPhase.Holding && Find.TickManager.TicksGame >= nextMealCheckTick)
            {
                nextMealCheckTick = Find.TickManager.TicksGame + CheckMealsInterval;
                DropMealsIfNeeded(map, lords);
            }
        }

        private TakeoverPhase GetPhase(Map map, List<Lord> lords)
        {
            if (FindShip(map)?.GetComp<CompHibernatable>().Running == true)
            {
                return TakeoverPhase.Boarding;
            }
            if (phase == TakeoverPhase.Seizing)
            {
                List<Pawn> raiders = lords.SelectMany(lord => lord.ownedPawns).Where(pawn => pawn.Spawned && !pawn.Downed).ToList();
                bool arrived = raiders.Count > 0 && raiders.Count(pawn => pawn.Position.InHorDistOf(spot, CampRadius)) * 2 >= raiders.Count;
                return arrived ? TakeoverPhase.Holding : TakeoverPhase.Seizing;
            }
            return TakeoverPhase.Holding;
        }

        // Vanilla sieges only look at the total number of meals, but these raiders stay a lot longer. Nobody shares what's in
        // their pockets, so there has to be something on the ground for everyone who has nothing left.
        private void DropMealsIfNeeded(Map map, List<Lord> lords)
        {
            int hungry = lords.SelectMany(lord => lord.ownedPawns).Count(pawn => CanContribute(pawn) && pawn.inventory?.Count(ThingDefOf.MealSurvivalPack) == 0);
            int meals = map.listerThings.ThingsOfDef(ThingDefOf.MealSurvivalPack).Where(meal => meal.Position.InHorDistOf(spot, CampRadius)).Sum(meal => meal.stackCount);
            if (meals < hungry)
            {
                int count = Mathf.Max(Worker.mealsPerResupply, hungry);
                List<Thing> resupply = new List<Thing>();
                while (count > 0)
                {
                    Thing stack = ThingMaker.MakeThing(ThingDefOf.MealSurvivalPack);
                    stack.stackCount = Mathf.Min(count, stack.def.stackLimit);
                    count -= stack.stackCount;
                    resupply.Add(stack);
                }
                DropPodUtility.DropThingsNear(spot, map, resupply, faction: faction);
            }
        }

        public void Notify_ShipGone(bool withFriends)
        {
            if (outcome == RaidOutcome.InProgress)
            {
                outcome = withFriends ? RaidOutcome.Satisfied : RaidOutcome.GaveUp;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref phase, "phase", TakeoverPhase.Seizing);
            Scribe_Values.Look(ref nextMealCheckTick, "nextMealCheckTick", 0);
        }

        public override string ToString()
        {
            return base.ToString() + $", {phase}";
        }
    }
}
