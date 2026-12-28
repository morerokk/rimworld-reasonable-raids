using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Goals;
using Verse;

namespace Rokk.ReasonableRaids.Retaliate
{
    /// <summary>
    /// Remembers what you did to each faction. Vanilla only remembers goodwill, which doesn't change for permanent enemies
    /// and for factions that already hate you.
    /// </summary>
    public class GrudgeTracker : GameComponent
    {
        private static Dictionary<HistoryEventDef, GrievanceDef> grievancesByGoodwillReason;

        private List<Grudge> grudges = new List<Grudge>();

        public GrudgeTracker(Game game)
        {
        }

        public static GrudgeTracker Current => Verse.Current.Game?.GetComponent<GrudgeTracker>();

        public IReadOnlyList<Grudge> Grudges => grudges;

        private static RaidGoalWorker_Retaliate Worker => (RaidGoalWorker_Retaliate)RaidGoalDefOf.RR_Retaliation.worker;

        public static bool TryGetGrievanceFor(HistoryEventDef goodwillReason, out GrievanceDef grievance)
        {
            if (grievancesByGoodwillReason == null)
            {
                grievancesByGoodwillReason = new Dictionary<HistoryEventDef, GrievanceDef>();
                foreach (GrievanceDef def in DefDatabase<GrievanceDef>.AllDefs)
                {
                    foreach (HistoryEventDef reason in def.goodwillReasons ?? Enumerable.Empty<HistoryEventDef>())
                    {
                        grievancesByGoodwillReason[reason] = def;
                    }
                }
            }
            return grievancesByGoodwillReason.TryGetValue(goodwillReason, out grievance);
        }

        public void Add(Faction faction, GrievanceDef def, float severity, string targetLabel = null)
        {
            // Temporary factions only exist for a single quest, and never raid
            if (faction == null || faction.IsPlayer || faction.temporary || faction.Hidden || faction.defeated || !faction.def.humanlikeFaction || severity <= 0f)
            {
                return;
            }
            Grudge grudge = GetOrAddGrudge(faction, def);
            if (def.replaces != null)
            {
                grudge.grievances.RemoveAll(existing => existing.def == def.replaces);
            }
            Grievance grievance = GetOrAddGrievance(grudge, def);
            grievance.targetLabel = targetLabel;
            grievance.deedTick = Find.TickManager.TicksGame;
            grievance.SetSeverity(grievance.Severity + severity);
        }

        /// <summary>The grudge that this faction's next raid would be about, or null if there is none.</summary>
        public Grudge ReadyGrudgeOf(Faction faction)
        {
            Grudge grudge = grudges.Find(candidate => candidate.faction == faction);
            return grudge != null && grudge.IsReady && grudge.Severity >= Worker.minSeverity ? grudge : null;
        }

        /// <summary>Picks a faction that wants to use this raid for revenge. Factions with a bigger grudge are more likely.</summary>
        public bool TryFindAvenger(IncidentParms parms, Predicate<Faction> canRaid, out Faction avenger)
        {
            avenger = null;
            if (grudges.Count == 0)
            {
                return false;
            }
            bool found = grudges
                .Where(grudge => ReadyGrudgeOf(grudge.faction) == grudge
                    && grudge.faction.HostileTo(Faction.OfPlayer)
                    // This also checks things like whether the raid is big enough for this faction
                    && PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroupWeighted(parms, out _, faction => faction == grudge.faction && canRaid(faction)))
                .TryRandomElementByWeight(grudge => grudge.Severity, out Grudge chosen);
            avenger = chosen?.faction;
            return found;
        }

        /// <summary>The faction sets out to get even. What happens to the grudge depends on how the raid goes.</summary>
        public void Remove(Faction faction)
        {
            grudges.RemoveAll(grudge => grudge.faction == faction);
        }

        /// <summary>The raid didn't get even, so the faction still holds a part of the grudge.</summary>
        public void Return(Faction faction, List<Grievance> grievances, float severityFactor)
        {
            if (faction.defeated || grievances.Count == 0)
            {
                return;
            }
            Grudge grudge = GetOrAddGrudge(faction, grievances[0].def);
            foreach (Grievance returned in grievances)
            {
                Grievance grievance = GetOrAddGrievance(grudge, returned.def);
                if (returned.deedTick > grievance.deedTick)
                {
                    grievance.deedTick = returned.deedTick;
                    grievance.targetLabel = returned.targetLabel;
                }
                grievance.SetSeverity(grievance.Severity + returned.Severity * severityFactor);
            }
        }

        private Grudge GetOrAddGrudge(Faction faction, GrievanceDef firstGrievance)
        {
            // A forgotten grudge shouldn't make them ready right away
            grudges.RemoveAll(existing => existing.Severity <= 0f);
            Grudge grudge = grudges.Find(existing => existing.faction == faction);
            if (grudge == null)
            {
                grudge = new Grudge { faction = faction, readyTick = Find.TickManager.TicksGame + firstGrievance.ticksToPrepare.RandomInRange };
                grudges.Add(grudge);
            }
            return grudge;
        }

        private static Grievance GetOrAddGrievance(Grudge grudge, GrievanceDef def)
        {
            Grievance grievance = grudge.grievances.Find(existing => existing.def == def);
            if (grievance == null)
            {
                grievance = new Grievance { def = def, deedTick = int.MinValue };
                grudge.grievances.Add(grievance);
            }
            return grievance;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref grudges, "grudges", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                grudges ??= new List<Grudge>();
                grudges.RemoveAll(grudge => grudge?.faction == null);
            }
        }
    }
}
