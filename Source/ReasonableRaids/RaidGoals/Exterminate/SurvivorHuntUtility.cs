using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Exterminate
{
    public static class SurvivorHuntUtility
    {
        /// <summary>The colony's people on this map, whether they can stand or not. Nobody goes after babies.</summary>
        public static IEnumerable<Pawn> Survivors(Map map)
        {
            return map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(pawn => pawn.RaceProps.Humanlike && !pawn.DevelopmentalStage.Baby());
        }

        /// <summary>Announces the hunters, and makes them arrive in a few days.</summary>
        public static void ScheduleHunt(Map map, Faction faction)
        {
            RaidGoalWorker_HuntSurvivors worker = (RaidGoalWorker_HuntSurvivors)ExterminateDefOf.RR_SurvivorHunt.worker;
            if (!IsHuntScheduled(map))
            {
                IncidentParms parms = new IncidentParms { target = map, faction = faction, forced = true };
                Find.Storyteller.incidentQueue.Add(ExterminateDefOf.RR_SurvivorHuntRaid, Find.TickManager.TicksGame + worker.ticksBeforeHunt.RandomInRange, parms);
            }
            Find.LetterStack.ReceiveLetter(
                "ReasonableRaids.SurvivorHunt.WarningLabel".Translate(),
                "ReasonableRaids.SurvivorHunt.WarningText".Translate(
                    faction.def.pawnsPlural,
                    faction.Name,
                    InDays(worker.ticksBeforeHunt.min),
                    InDays(worker.ticksBeforeHunt.max)).CapitalizeFirst(),
                LetterDefOf.ThreatSmall,
                new TargetInfo(map.Center, map));
        }

        private static string InDays(int ticks)
        {
            return ticks.TicksToDays().ToString("0.#");
        }

        private static bool IsHuntScheduled(Map map)
        {
            foreach (QueuedIncident queued in Find.Storyteller.incidentQueue)
            {
                if (queued.FiringIncident.def == ExterminateDefOf.RR_SurvivorHuntRaid && queued.FiringIncident.parms.target == map)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
