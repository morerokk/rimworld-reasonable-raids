using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Rokk.ReasonableRaids.RaidGoals.Turncoat
{
    /// <summary>Remembers which faction your colonists came from. The game itself forgets that as soon as someone joins you.</summary>
    public class TurncoatTracker : GameComponent
    {
        private class Turncoat : IExposable
        {
            public Pawn pawn;
            public Faction faction;
            /// <summary>When they joined you, or when their old faction last tried to get them back.</summary>
            public int sinceTick;

            public void ExposeData()
            {
                Scribe_References.Look(ref pawn, "pawn");
                Scribe_References.Look(ref faction, "faction");
                Scribe_Values.Look(ref sinceTick, "sinceTick", 0);
            }
        }

        private List<Turncoat> turncoats = new List<Turncoat>();

        public TurncoatTracker(Game game)
        {
        }

        public static TurncoatTracker Current => Verse.Current.Game?.GetComponent<TurncoatTracker>();

        public void Notify_ChangedFaction(Pawn pawn, Faction oldFaction, Faction newFaction)
        {
            Forget(pawn);
            // Temporary factions never raid, and hidden ones only do that in space, where raids have no goals
            if (newFaction == Faction.OfPlayer && oldFaction != null && oldFaction.def.humanlikeFaction && !oldFaction.temporary && !oldFaction.Hidden)
            {
                turncoats.Add(new Turncoat { pawn = pawn, faction = oldFaction, sinceTick = Find.TickManager.TicksGame });
            }
        }

        /// <summary>The colonist on this map who left this faction the longest ago, or null if there is none.</summary>
        /// <param name="minTicks">They don't come for people who left them more recently than this.</param>
        public Pawn FindTurncoatOf(Faction faction, Map map, int minTicks)
        {
            return TurncoatsOf(faction, minTicks).FirstOrDefault(pawn => pawn.Spawned && pawn.Map == map);
        }

        /// <summary>All colonists who left this faction and who they want back, wherever they are. The one who left the longest ago comes first.</summary>
        /// <param name="minTicks">They don't come for people who left them more recently than this.</param>
        public IEnumerable<Pawn> TurncoatsOf(Faction faction, int minTicks)
        {
            return turncoats
                .Where(turncoat => turncoat.faction == faction
                    && turncoat.pawn is Pawn pawn
                    && !pawn.Dead
                    // Slaves didn't choose to leave, and lodgers go back by themselves
                    && pawn.IsFreeNonSlaveColonist && !pawn.IsQuestLodger()
                    // They wait until a baby is old enough to walk
                    && !pawn.DevelopmentalStage.Baby()
                    && Find.TickManager.TicksGame >= turncoat.sinceTick + minTicks)
                .OrderBy(turncoat => turncoat.sinceTick)
                .Select(turncoat => turncoat.pawn);
        }

        /// <summary>Their old faction didn't manage to get them back, and leaves them alone for a while.</summary>
        public void Notify_RaidFailed(Pawn pawn)
        {
            if (turncoats.Find(turncoat => turncoat.pawn == pawn) is Turncoat found)
            {
                found.sinceTick = Find.TickManager.TicksGame;
            }
        }

        public void Forget(Pawn pawn)
        {
            turncoats.RemoveAll(turncoat => turncoat.pawn == pawn);
        }

        /// <summary>Usually should only be used by debug actions.</summary>
        internal void MakeTurncoat(Pawn pawn, Faction faction)
        {
            Forget(pawn);
            turncoats.Add(new Turncoat { pawn = pawn, faction = faction, sinceTick = -GenDate.TicksPerYear });
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                turncoats.RemoveAll(turncoat => turncoat.pawn == null || turncoat.pawn.Dead || turncoat.pawn.Discarded);
            }
            Scribe_Collections.Look(ref turncoats, "turncoats", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                turncoats ??= new List<Turncoat>();
                turncoats.RemoveAll(turncoat => turncoat?.pawn == null || turncoat.faction == null);
            }
        }

        public override string ToString()
        {
            return turncoats.Select(turncoat => $"{turncoat.pawn} left {turncoat.faction} at tick {turncoat.sinceTick}").ToStringSafeEnumerable();
        }
    }
}
