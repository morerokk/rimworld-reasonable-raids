using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Exterminate
{
    /// <summary>
    /// Keeps track of everyone and everything that can fight for the colony, and how much of it has been taken out since
    /// the raid started. Works for any kind of colony, whether it relies on turrets or on people.
    /// </summary>
    public class ColonyDefence : IExposable
    {
        private class Defender : IExposable
        {
            /// <summary>Null once it's been taken out.</summary>
            public Thing thing;
            public int id;
            public float strength;
            public bool isPerson;
            public bool takenOut;

            public bool IsOn(Map map)
            {
                return thing != null && !thing.Destroyed && thing.MapHeld == map;
            }

            /// <summary>This stays that way, even if someone gets back on their feet later.</summary>
            public void TakeOut()
            {
                takenOut = true;
                thing = null;
            }

            public void ExposeData()
            {
                Scribe_References.Look(ref thing, "thing");
                Scribe_Values.Look(ref id, "id", 0);
                Scribe_Values.Look(ref strength, "strength", 0f);
                Scribe_Values.Look(ref isPerson, "isPerson", false);
                Scribe_Values.Look(ref takenOut, "takenOut", false);
            }
        }

        private List<Defender> defenders = new List<Defender>();

        /// <summary>Counts what the colony has when the raid starts.</summary>
        public void CountAll(Map map, DefenceStrengths strengths)
        {
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (building is Building_Turret turret && IsWorking(turret))
                {
                    Add(turret, strengths.StrengthOf(turret), isPerson: false);
                }
            }
            CountPawns(map, strengths);
        }

        public void Notify_TurretDestroyed(Building_Turret turret)
        {
            defenders.Find(defender => defender.thing == turret)?.TakeOut();
        }

        public void Update(Map map, DefenceStrengths strengths)
        {
            CountDownedPawns();
            // Someone may come home during the raid
            CountPawns(map, strengths);
        }

        /// <summary>The part of the defence that's been taken out. Whoever left the map isn't part of the defence anymore.</summary>
        public float FractionTakenOut(Map map)
        {
            float lost = defenders.Where(defender => defender.takenOut).Sum(defender => defender.strength);
            float remaining = defenders.Where(defender => !defender.takenOut && defender.IsOn(map)).Sum(defender => defender.strength);
            return lost > 0f ? lost / (lost + remaining) : 0f;
        }

        /// <summary>Whether people were taken out, and there's at most one left standing.</summary>
        public bool AlmostNobodyLeftStanding(Map map)
        {
            return defenders.Any(defender => defender.isPerson && defender.takenOut)
                && defenders.Count(defender => defender.isPerson && !defender.takenOut && defender.IsOn(map)) <= 1;
        }

        /// <summary>Everyone and everything that still has to be taken out, and can be attacked right now.</summary>
        public IEnumerable<Thing> RemainingTargets(Map map)
        {
            return defenders
                .Where(defender => !defender.takenOut && defender.thing != null && defender.thing.Spawned && defender.thing.Map == map)
                .Select(defender => defender.thing);
        }

        // Turrets that don't work are only decoration
        private static bool IsWorking(Building_Turret turret)
        {
            return turret.TryGetComp<CompPowerTrader>()?.PowerOn != false
                && turret.TryGetComp<CompRefuelable>()?.HasFuel != false
                && !turret.IsBrokenDown();
        }

        private void CountPawns(Map map, DefenceStrengths strengths)
        {
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (!pawn.Downed && !defenders.Any(defender => defender.id == pawn.thingIDNumber) && strengths.StrengthOf(pawn) is float strength && strength > 0f)
                {
                    Add(pawn, strength, pawn.RaceProps.Humanlike);
                }
            }
        }

        private void Add(Thing thing, float strength, bool isPerson)
        {
            defenders.Add(new Defender { thing = thing, id = thing.thingIDNumber, strength = strength, isPerson = isPerson });
        }

        private void CountDownedPawns()
        {
            foreach (Defender defender in defenders)
            {
                if (defender.thing is Pawn pawn && (pawn.Dead || pawn.Downed))
                {
                    defender.TakeOut();
                }
            }
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // Someone who's gone by now can't be saved anymore
                CountDownedPawns();
            }
            Scribe_Collections.Look(ref defenders, "defenders", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                defenders ??= new List<Defender>();
                defenders.RemoveAll(defender => defender == null);
            }
        }

        public override string ToString()
        {
            return $"{defenders.Count(defender => defender.takenOut)}/{defenders.Count} defenders taken out";
        }
    }
}
