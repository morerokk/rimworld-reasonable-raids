using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Rokk.ReasonableRaids.Abduct;
using Rokk.ReasonableRaids.Goals;
using Rokk.ReasonableRaids.Targeted;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Turncoat
{
    /// <summary>
    /// The raiders wait in peace for you to hand someone over. If that doesn't happen, they come and get them, dead or alive.
    /// </summary>
    public class RaidPlan_Turncoat : RaidPlan_Targeted
    {
        public Pawn person;
        private bool dealtWith;

        protected override DutyDef Duty => TurncoatDefOf.RR_FetchTurncoat;

        protected override string LetterDetail => person.NameShortColored.Resolve();

        public override string PaymentLabel => person?.LabelShort ?? "";

        public override string AcceptLabel => "ReasonableRaids.Turncoat.Accept".Translate(PaymentLabel);

        public override bool AttacksWhenRefused => true;

        public override string CantOfferReason => "ReasonableRaids.Turncoat.CantWalk".Translate(PaymentLabel);

        public override bool TryMakeOffer(Pawn negotiator, out List<ThingCount> offer)
        {
            offer = new List<ThingCount>();
            if (person == null || !person.Spawned || person.Downed || person.InMentalState)
            {
                return false;
            }
            offer.Add(new ThingCount(person, 1));
            return true;
        }

        public override string GetOfferText(List<ThingCount> offer)
        {
            return "ReasonableRaids.Turncoat.OfferText".Translate(faction.def.pawnsPlural, faction.NameColored, person.NameShortColored).Resolve().CapitalizeFirst();
        }

        /// <summary>They walk out together with the raiders.</summary>
        public override void AcceptOffer(List<ThingCount> offer)
        {
            Lord lord = LordsOn(person.Map).First();
            PawnDiedOrDownedThoughtsUtility.TryGiveThoughts(person, null, PawnDiedOrDownedThoughtsKind.Banished);
            person.SetFaction(faction);
            lord.AddPawn(person);
            dealtWith = true;
        }

        protected override bool CanContribute(Pawn pawn)
        {
            return CarryUtility.CanCarryOff(pawn);
        }

        protected override float GetProgress(Map map, List<Lord> lords)
        {
            dealtWith |= person == null || person.Dead || IsBeingCarriedOff();
            return dealtWith ? wanted : 0f;
        }

        private bool IsBeingCarriedOff()
        {
            return person.ParentHolder is Pawn_CarryTracker carrier && RaidGoalWorker_Abduct.IsCarryingCaptive(carrier.pawn) && carrier.pawn.Faction == faction;
        }

        public override void Update(Map map, List<Lord> lords)
        {
            if (person != null && IsBeingCarriedOff())
            {
                RaidPlan_Abduct.TieUp(person);
            }
            base.Update(map, lords);
        }

        public override void Notify_PawnLost(Pawn pawn, PawnLostCondition condition)
        {
            // Whoever was handed over was never part of the raid's strength
            if (pawn != person)
            {
                base.Notify_PawnLost(pawn, condition);
            }
            if (condition == PawnLostCondition.ExitedMap && person != null && pawn.carryTracker?.CarriedThing == person)
            {
                RaidPlan_Abduct.PatchUp(person);
            }
        }

        public override void Notify_RaidOver()
        {
            if (person == null)
            {
                return;
            }
            if (person.Faction == Faction.OfPlayer && person.Spawned)
            {
                TurncoatTracker.Current.Notify_RaidFailed(person);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving && person != null && person.Discarded)
            {
                person = null;
            }
            Scribe_References.Look(ref person, "person");
            Scribe_Values.Look(ref dealtWith, "dealtWith", false);
        }

        public override string ToString()
        {
            return base.ToString() + $", after {person}, dealt with {dealtWith}";
        }
    }

    [DefOf]
    public static class TurncoatDefOf
    {
        public static DutyDef RR_FetchTurncoat;
        public static JobDef RR_PatchUpCaptive;

        static TurncoatDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TurncoatDefOf));
        }
    }
}
