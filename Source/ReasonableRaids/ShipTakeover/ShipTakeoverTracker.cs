using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Rokk.ReasonableRaids.Goals;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace Rokk.ReasonableRaids.ShipTakeover
{
    /// <summary>
    /// Counts down to the moment that raiders fly off with a ship, and makes factions who both want it fight each other.
    /// </summary>
    public class ShipTakeoverTracker : MapComponent
    {
        private const int UpdateInterval = 60;

        /// <summary>Two factions who normally leave each other alone, but are enemies as long as they both want this ship.</summary>
        private class Feud : IExposable
        {
            public Faction first;
            public Faction second;
            public FactionRelationKind normalRelation;

            public bool IsBetween(Faction a, Faction b)
            {
                return (first == a && second == b) || (first == b && second == a);
            }

            public void ExposeData()
            {
                Scribe_References.Look(ref first, "first");
                Scribe_References.Look(ref second, "second");
                Scribe_Values.Look(ref normalRelation, "normalRelation", FactionRelationKind.Neutral);
            }
        }

        private List<Feud> feuds = new List<Feud>();
        /// <summary>The reactor of the ship that raiders are leaving with. Null if nobody is.</summary>
        private Building ship;
        private int takeoffTick;
        private List<Pawn> raidersAboard = new List<Pawn>();

        public ShipTakeoverTracker(Map map) : base(map)
        {
        }

        public bool IsCountingDown => ship != null;

        private static RaidGoalWorker_ShipTakeover Worker => (RaidGoalWorker_ShipTakeover)ShipTakeoverDefOf.RR_ShipTakeover.worker;

        private IEnumerable<RaidPlan_ShipTakeover> Plans => map.GetComponent<RaidPlanTracker>().Plans.OfType<RaidPlan_ShipTakeover>();

        /// <summary>Whether there are so many raiders at the ship that nobody else dares to come.</summary>
        public bool IsCrowded => Plans.Where(plan => plan.outcome == RaidOutcome.InProgress)
            .SelectMany(plan => plan.LordsOn(map))
            .Sum(lord => lord.ownedPawns.Count) >= Worker.maxRaidersAtShip;

        public void Notify_RaiderAboard(Building reactor, Pawn raider)
        {
            raidersAboard.Add(raider);
            if (ship != null)
            {
                return;
            }
            ship = reactor;
            takeoffTick = Find.TickManager.TicksGame + Worker.ticksToTakeoff;
            Find.LetterStack.ReceiveLetter(
                "ReasonableRaids.ShipTakeover.BoardingLabel".Translate(),
                "ReasonableRaids.ShipTakeover.BoardingText".Translate(raider.Faction.def.pawnsPlural, raider.Faction.NameColored, Worker.ticksToTakeoff.ToStringTicksToPeriod()).Resolve().CapitalizeFirst(),
                LetterDefOf.ThreatBig,
                reactor);
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % UpdateInterval != 0)
            {
                return;
            }
            UpdateFeuds();
            UpdateThrownOutRaiders();
            if (ship != null)
            {
                UpdateCountdown();
            }
        }

        /// <summary>Raiders who were pulled out of the ship go back to their friends. If there are none left, they go home.</summary>
        private void UpdateThrownOutRaiders()
        {
            raidersAboard.RemoveAll(raider => raider == null || raider.Dead || raider.Destroyed);
            foreach (Pawn raider in raidersAboard.Where(raider => raider.Spawned && !raider.Downed).ToList())
            {
                raidersAboard.Remove(raider);
                if (raider.GetLord() != null || raider.IsPrisoner || raider.Faction == null)
                {
                    continue;
                }
                Lord lord = Plans.Where(plan => plan.faction == raider.Faction && plan.outcome == RaidOutcome.InProgress).SelectMany(plan => plan.LordsOn(map)).FirstOrDefault();
                if (lord != null)
                {
                    lord.AddPawn(raider);
                }
                else
                {
                    LordMaker.MakeNewLord(raider.Faction, new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: true, canDefendSelf: true), map, Gen.YieldSingle(raider));
                }
            }
        }

        private void UpdateCountdown()
        {
            if (!ship.Spawned || !ShipTakeoverUtility.HasAllParts(ship) || !ShipTakeoverUtility.RaidersAboard(ship).Any())
            {
                ship = null;
                Messages.Message("ReasonableRaids.ShipTakeover.Stopped".Translate(), MessageTypeDefOf.PositiveEvent);
            }
            else if (Find.TickManager.TicksGame >= takeoffTick)
            {
                TakeOff();
            }
        }

        private void TakeOff()
        {
            List<Building> parts = ShipTakeoverUtility.PartsOf(ship);
            List<Pawn> raiders = ShipTakeoverUtility.RaidersAboard(ship).ToList();
            TargetInfo place = new TargetInfo(ship.Position, map);
            ship = null;

            foreach (Building_CryptosleepCasket casket in parts.OfType<Building_CryptosleepCasket>().Where(casket => casket.HasAnyContents && !ShipTakeoverUtility.IsRaiderInside(casket)))
            {
                // Nobody gets taken along by accident
                casket.EjectContents();
            }
            SoundDefOf.ShipTakeoff.PlayOneShotOnCamera(map);
            foreach (Building part in parts)
            {
                FleckMaker.ThrowSmoke(part.DrawPos, map, 3f);
                FleckMaker.ThrowFireGlow(part.DrawPos, map, 2f);
            }
            List<Faction> factions = raiders.Select(raider => raider.Faction).Distinct().ToList();
            foreach (Pawn leader in raiders.Where(PawnUtility.IsFactionLeader))
            {
                leader.Faction.Notify_LeaderLost();
            }
            foreach (Building part in parts)
            {
                // Everyone inside disappears with it, just like when you leave with a ship yourself
                part.Destroy();
            }

            Find.LetterStack.ReceiveLetter(
                "ReasonableRaids.ShipTakeover.GoneLabel".Translate(),
                "ReasonableRaids.ShipTakeover.GoneText".Translate(raiders.Count, factions.Select(faction => faction.NameColored.Resolve()).ToCommaList(useAnd: true)).Resolve().CapitalizeFirst(),
                LetterDefOf.NegativeEvent,
                place);
            foreach (RaidPlan_ShipTakeover plan in Plans)
            {
                plan.Notify_ShipGone(factions.Contains(plan.faction));
            }
        }

        private void UpdateFeuds()
        {
            List<Faction> factions = Plans.Where(plan => plan.outcome == RaidOutcome.InProgress).Select(plan => plan.faction).Distinct().ToList();
            for (int i = feuds.Count - 1; i >= 0; i--)
            {
                if (!factions.Contains(feuds[i].first) || !factions.Contains(feuds[i].second))
                {
                    End(feuds[i]);
                    feuds.RemoveAt(i);
                }
            }
            for (int i = 0; i < factions.Count; i++)
            {
                for (int j = i + 1; j < factions.Count; j++)
                {
                    if (!factions[i].HostileTo(factions[j]))
                    {
                        Start(factions[i], factions[j]);
                    }
                }
            }
        }

        private void Start(Faction first, Faction second)
        {
            feuds.Add(new Feud { first = first, second = second, normalRelation = first.RelationKindWith(second) });
            SetRelation(first, second, FactionRelationKind.Hostile);
            Messages.Message("ReasonableRaids.ShipTakeover.Feud".Translate(first.Name, second.Name), MessageTypeDefOf.NeutralEvent);
        }

        private static void End(Feud feud)
        {
            if (feud.first != null && feud.second != null && feud.first.HostileTo(feud.second))
            {
                SetRelation(feud.first, feud.second, feud.normalRelation);
            }
        }

        // Vanilla's own method for this refuses factions that use goodwill. Goodwill between two factions that aren't the
        // player's never changes, so it won't get in the way.
        private static void SetRelation(Faction first, Faction second, FactionRelationKind kind)
        {
            FactionRelationKind previous = first.RelationKindWith(second);
            first.RelationWith(second).kind = kind;
            second.RelationWith(first).kind = kind;
            first.Notify_RelationKindChanged(second, previous, false, null, GlobalTargetInfo.Invalid, out _);
            second.Notify_RelationKindChanged(first, previous, false, null, GlobalTargetInfo.Invalid, out _);
        }

        public override void MapRemoved()
        {
            feuds.ForEach(End);
            feuds.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref feuds, "feuds", LookMode.Deep);
            Scribe_References.Look(ref ship, "ship");
            Scribe_Values.Look(ref takeoffTick, "takeoffTick", 0);
            Scribe_Collections.Look(ref raidersAboard, "raidersAboard", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                raidersAboard ??= new List<Pawn>();
                feuds ??= new List<Feud>();
                feuds.RemoveAll(feud => feud == null);
            }
        }
    }
}
