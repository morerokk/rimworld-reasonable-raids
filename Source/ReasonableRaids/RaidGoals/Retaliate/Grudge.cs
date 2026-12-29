using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Retaliate
{
    /// <summary>One kind of thing that a faction holds against you. Doing it again makes it worse.</summary>
    public class Grievance : IExposable
    {
        public GrievanceDef def;
        /// <summary>The name of what you did it to. Can be empty.</summary>
        public string targetLabel;
        /// <summary>When you last did it.</summary>
        public int deedTick;
        private float severity;
        private int severityTick;

        /// <summary>How bad it still is. This slowly goes down to zero.</summary>
        public float Severity => severity * Mathf.Clamp01(1f - (Find.TickManager.TicksGame - severityTick) / (def.daysToForget * GenDate.TicksPerDay));

        public string DeedText
        {
            get
            {
                int ticksAgo = Find.TickManager.TicksGame - deedTick;
                int wholeDays = Mathf.RoundToInt((float)ticksAgo / GenDate.TicksPerDay);
                string timeAgo = (ticksAgo < GenDate.TicksPerDay ? ticksAgo : wholeDays * GenDate.TicksPerDay).ToStringTicksToPeriodVague();
                return def.deedText.Formatted(targetLabel, timeAgo).Resolve();
            }
        }

        public void SetSeverity(float newSeverity)
        {
            severity = Mathf.Min(newSeverity, def.maxSeverity);
            severityTick = Find.TickManager.TicksGame;
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref targetLabel, "targetLabel");
            Scribe_Values.Look(ref deedTick, "deedTick", 0);
            Scribe_Values.Look(ref severity, "severity", 0f);
            Scribe_Values.Look(ref severityTick, "severityTick", 0);
        }

        public override string ToString()
        {
            return $"{def.defName} {targetLabel} {Severity:P0}";
        }
    }

    /// <summary>Everything a single faction wants revenge for.</summary>
    public class Grudge : IExposable
    {
        public Faction faction;
        public List<Grievance> grievances = new List<Grievance>();
        /// <summary>From this moment on, their next raid is about the grudge.</summary>
        public int readyTick;

        public float Severity => grievances.Sum(grievance => grievance.Severity);

        public bool IsReady => Find.TickManager.TicksGame >= readyTick;

        public void ExposeData()
        {
            Scribe_References.Look(ref faction, "faction");
            Scribe_Collections.Look(ref grievances, "grievances", LookMode.Deep);
            Scribe_Values.Look(ref readyTick, "readyTick", 0);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                grievances ??= new List<Grievance>();
                grievances.RemoveAll(grievance => grievance?.def == null);
            }
        }

        public override string ToString()
        {
            return $"{faction} ({(IsReady ? "ready" : $"ready in {readyTick - Find.TickManager.TicksGame} ticks")}): {grievances.ToStringSafeEnumerable()}";
        }
    }
}
