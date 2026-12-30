using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Rokk.ReasonableRaids.RaidGoals;
using Rokk.ReasonableRaids.RaidGoals.Abduct;
using Verse;
using Verse.AI.Group;

namespace Rokk.ReasonableRaids.Escape
{
    /// <summary>
    /// Waits for raiders in space, and is their only way out. Everyone and everything aboard is only really gone once it has
    /// taken off. If it's destroyed before that, it all comes out again.
    /// </summary>
    public class Building_RaiderShuttle : Building, IThingHolder
    {
        private const int CheckInterval = 60;

        private ThingOwner<Thing> innerContainer;
        private bool takingOff;

        public Building_RaiderShuttle()
        {
            innerContainer = new ThingOwner<Thing>(this);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return innerContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, innerContainer);
        }

        private IEnumerable<Pawn> Raiders => innerContainer.OfType<Pawn>().Where(pawn => pawn.Faction == Faction);

        private IEnumerable<Pawn> Captives => innerContainer.OfType<Pawn>().Where(pawn => pawn.Faction != Faction);

        /// <summary>Lets a raider in, together with whatever they're carrying. For the raid, this counts as having left the map.</summary>
        public void Board(Pawn raider)
        {
            // In the same order as when someone walks off the map: the plan has to see what they're carrying
            raider.GetLord()?.Notify_PawnLost(raider, PawnLostCondition.ExitedMap);
            if (raider.carryTracker?.CarriedThing is Thing carried)
            {
                raider.carryTracker.innerContainer.TryTransferToContainer(carried, innerContainer, carried.stackCount);
            }
            raider.DeSpawnOrDeselect();
            innerContainer.TryAdd(raider);
        }

        protected override void Tick()
        {
            base.Tick();
            if (Spawned && this.IsHashIntervalTick(CheckInterval) && !IsAnyoneStillComing())
            {
                TakeOff();
            }
        }

        private RaidPlan Plan => Map.GetComponent<RaidPlanTracker>().Plans.FirstOrDefault(plan => plan.shuttle == this);

        private List<Pawn> RaidersOutside()
        {
            return Plan?.LordsOn(Map).SelectMany(lord => lord.ownedPawns).ToList() ?? new List<Pawn>();
        }

        private bool IsAnyoneStillComing()
        {
            // Some may still be in a drop pod. Others may have flown off with the player's gravship.
            return RaidersOutside().Any(raider => raider.MapHeld == Map && (!raider.Spawned || EscapeUtility.TryFindExit(raider, out _, TraverseMode.PassAllDestroyableThings)));
        }

        private void TakeOff()
        {
            Map map = Map;
            List<Pawn> leftBehind = RaidersOutside().Where(raider => raider.MapHeld == map).ToList();
            ForgetShuttle();
            EscapeUtility.Strand(Faction, map, leftBehind);

            RemoveContents();
            IntVec3 position = Position;
            Rot4 rotation = Rotation;
            takingOff = true;
            Destroy();
            GenSpawn.Spawn(SkyfallerMaker.MakeSkyfaller(EscapeDefOf.RR_RaiderShuttleLeaving), position, map, rotation);
        }

        /// <summary>Everyone and everything aboard is gone for good.</summary>
        public void RemoveContents()
        {
            List<Pawn> raiders = Raiders.ToList();
            foreach (Pawn captive in Captives.ToList())
            {
                innerContainer.Remove(captive);
                if (!captive.Dead)
                {
                    Faction.kidnapped.Kidnap(captive, raiders.FirstOrDefault());
                }
            }
            foreach (Pawn raider in raiders)
            {
                innerContainer.Remove(raider);
                raider.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Invalid);
            }
            innerContainer.ClearAndDestroyContentsOrPassToWorld(DestroyMode.QuestLogic);
        }

        public override void PreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            base.PreApplyDamage(ref dinfo, out absorbed);
            // Careless raiders would strand themselves
            absorbed |= dinfo.Instigator?.Faction == Faction;
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (!Spawned || takingOff)
            {
                base.Destroy(mode);
                return;
            }

            Map map = Map;
            IntVec3 position = Position;
            // Dropping people on the shuttle's own place could put them on the wrong side of a wall
            IntVec3 exit = GenAdj.CellsAdjacentCardinal(this).Where(cell => cell.InBounds(map) && cell.Standable(map)).FirstOrFallback(position);
            List<Pawn> raiders = Raiders.Concat(RaidersOutside().Where(raider => raider.MapHeld == map)).ToList();
            List<Pawn> captives = Captives.ToList();
            ForgetShuttle();
            innerContainer.TryDropAll(exit, map, ThingPlaceMode.Near);
            foreach (Hediff tiedUp in captives.Select(captive => captive.health.hediffSet.GetFirstHediffOfDef(AbductDefOf.RR_TiedUp)).Where(hediff => hediff != null))
            {
                tiedUp.pawn.health.RemoveHediff(tiedUp);
            }
            base.Destroy(mode);

            EscapeUtility.Strand(Faction, map, raiders);
            if (raiders.Any(raider => !raider.Dead && !raider.Downed))
            {
                Messages.Message("ReasonableRaids.RaiderShuttle.Destroyed".Translate(Faction.def.pawnsPlural, Faction.Name).CapitalizeFirst(), new TargetInfo(position, map), MessageTypeDefOf.ThreatBig);
            }
        }

        private void ForgetShuttle()
        {
            if (Plan is RaidPlan plan)
            {
                plan.shuttle = null;
            }
        }

        public override string GetInspectString()
        {
            List<string> aboard = Captives.Select(captive => captive.LabelShortCap).ToList();
            int raiderCount = Raiders.Count();
            if (raiderCount > 0)
            {
                aboard.Add($"{raiderCount} {(raiderCount == 1 ? Faction.def.pawnSingular : Faction.def.pawnsPlural)}");
            }
            string inspectString = base.GetInspectString();
            if (aboard.Count > 0)
            {
                inspectString += (inspectString.NullOrEmpty() ? "" : "\n") + "ReasonableRaids.RaiderShuttle.Aboard".Translate(aboard.ToCommaList());
            }
            return inspectString;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
        }
    }
}
