using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Escape;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.RaidGoals
{
    public enum RaidOutcome : byte
    {
        InProgress,
        Satisfied,
        TooManyLosses,
        GaveUp,
        PaidOff
    }

    /// <summary>
    /// The goal and progress of a single raid. A raid can be split into several lords (groups), which all share one plan.
    /// The base class leaves the raid's vanilla behaviour alone.
    /// </summary>
    public class RaidPlan : IExposable
    {
        public RaidGoalDef goal;
        public Faction faction;
        public RaidOutcome outcome;
        public int pawnsTotal;
        public int pawnsLost;
        public List<int> lordIds = new List<int>();

        /// <summary>Whether raiders who were waiting in peace are done with that, for example because the player attacked them.</summary>
        public bool truceOver;

        /// <summary>Only for raids in space: where the raiders' shuttle goes.</summary>
        public ShuttleDock dock;

        /// <summary>The raiders' only way out in space. Null once it's gone.</summary>
        public Building_RaiderShuttle shuttle;

        /// <summary>What raiders do when it's time to go.</summary>
        public DutyDef LeaveDuty => dock != null ? EscapeDefOf.RR_LeaveByShuttle : DutyDefOf.ExitMapBest;

        public List<Lord> LordsOn(Map map)
        {
            return map.lordManager.lords.Where(lord => lordIds.Contains(lord.loadID)).ToList();
        }

        /// <summary>Fills in {2} of the goal's letter text.</summary>
        protected virtual string LetterDetail => "";

        /// <summary>Fills in {3} of the goal's letter text.</summary>
        protected virtual string LetterExtraDetail => "";

        public string LetterText => goal.letterText.Formatted(faction.def.pawnsPlural, faction.Name.ApplyTag(faction), LetterDetail, LetterExtraDetail).Resolve().Trim().CapitalizeFirst();

        /// <summary>
        /// Whether these raiders can do what they came for. This runs once they exist, but before the player hears about them.
        /// If not, it becomes a vanilla raid.
        /// </summary>
        public virtual bool IsPossibleFor(List<Pawn> raiders)
        {
            // Animals and mechs can't negotiate
            return !goal.CanBePaidOff || raiders.Any(raider => raider.RaceProps.Humanlike);
        }

        /// <summary>Whether the raiders don't attack anyone at first, so the letter shouldn't say that they do.</summary>
        public virtual bool StartsInPeace => goal.CanBePaidOff;

        // The members below are only used when goal.CanBePaidOff

        /// <summary>What the raiders want, for the menu option to offer it.</summary>
        public virtual string PaymentLabel => "";

        /// <summary>Picks things from the colony's stockpiles that the raiders would leave for.</summary>
        /// <returns>Whether the colony has enough.</returns>
        public virtual bool TryMakeOffer(Pawn negotiator, out List<ThingCount> offer)
        {
            offer = new List<ThingCount>();
            return false;
        }

        /// <summary>Why <see cref="TryMakeOffer"/> isn't possible, for the menu option.</summary>
        public virtual string CantOfferReason => "ReasonableRaids.OfferPayment.NotEnough".Translate();

        /// <summary>The button to really hand it over.</summary>
        public virtual string AcceptLabel => "ReasonableRaids.OfferPayment.Accept".Translate();

        /// <summary>What the player is asked before they really hand it over.</summary>
        public virtual string GetOfferText(List<ThingCount> offer)
        {
            return "ReasonableRaids.OfferPayment.Text".Translate(faction.def.pawnsPlural, faction.NameColored, GenLabel.ThingsLabel(offer)).CapitalizeFirst();
        }

        /// <summary>
        /// The window where the player makes an offer, for plans that need more than a yes or no. If this is null, the player
        /// is asked whether to hand over what <see cref="TryMakeOffer"/> picked.
        /// </summary>
        public virtual Window MakeOfferWindow(Pawn negotiator)
        {
            return null;
        }

        /// <summary>The raiders take what they were offered.</summary>
        public virtual void AcceptOffer(List<ThingCount> offer)
        {
            foreach (ThingCount thingCount in offer)
            {
                thingCount.Thing.SplitOff(thingCount.Count).Destroy();
            }
        }

        /// <summary>Whether these raiders expect an answer, and attack if it's no.</summary>
        public virtual bool AttacksWhenRefused => false;

        /// <summary>Runs when the raiders have arrived, just before they get their lords.</summary>
        public virtual void Notify_RaidStarted(Map map, List<Pawn> raiders)
        {
        }

        /// <summary>Runs when none of the raiders are left on the map, for whatever reason.</summary>
        public virtual void Notify_RaidOver()
        {
        }

        /// <summary>
        /// Changes the behaviour of one of the raid's lords. This also runs when loading a save, and has to produce
        /// the same graph again, because the game saves the lord's progress by index.
        /// </summary>
        public virtual void ModifyGraph(Lord lord, StateGraph graph)
        {
        }

        /// <summary>Runs every 60 ticks while the raid has raiders on the map, also when they're already leaving.</summary>
        public virtual void Update(Map map, List<Lord> lords)
        {
            if (outcome == RaidOutcome.InProgress)
            {
                UpdateProgress(map, lords);
            }
        }

        /// <summary>Decides whether the raid is over.</summary>
        protected virtual void UpdateProgress(Map map, List<Lord> lords)
        {
        }

        /// <summary>Sends the shuttle that the raiders will leave with, if they need one.</summary>
        public void SendShuttle(Map map)
        {
            if (dock == null)
            {
                return;
            }
            shuttle = (Building_RaiderShuttle)ThingMaker.MakeThing(EscapeDefOf.RR_RaiderShuttle);
            shuttle.SetFaction(faction);
            // The game also uses this for the shuttle on its way down
            shuttle.Rotation = dock.rotation;
            GenSpawn.Spawn(SkyfallerMaker.MakeSkyfaller(EscapeDefOf.RR_RaiderShuttleIncoming, shuttle), dock.position, map, dock.rotation);
        }

        public virtual void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            // The same conditions that vanilla counts towards raiders fleeing
            if (condition == PawnLostCondition.Incapped || condition == PawnLostCondition.Killed || condition == PawnLostCondition.MadePrisoner)
            {
                pawnsLost++;
            }
        }

        public virtual void ExposeData()
        {
            Scribe_Defs.Look(ref goal, "goal");
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref outcome, "outcome", RaidOutcome.InProgress);
            Scribe_Deep.Look(ref dock, "dock");
            Scribe_References.Look(ref shuttle, "shuttle");
            Scribe_Values.Look(ref pawnsTotal, "pawnsTotal", 0);
            Scribe_Values.Look(ref pawnsLost, "pawnsLost", 0);
            Scribe_Collections.Look(ref lordIds, "lordIds", LookMode.Value);
            Scribe_Values.Look(ref truceOver, "truceOver", false);
        }

        public override string ToString()
        {
            return $"{goal.defName} ({outcome}): lost {pawnsLost}/{pawnsTotal}";
        }
    }
}
