using System.Linq;
using HarmonyLib;
using Rokk.ReasonableRaids.RaidGoals;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids
{
    public class Core : Mod
    {
        public static Harmony Harmony { get; private set; }
        public static Settings Settings { get; private set; }

        private Vector2 scrollPosition;
        private float contentHeight;

        public Core(ModContentPack content) : base(content)
        {
            Harmony = new Harmony("rokk.reasonableraids");
            Settings = GetSettings<Settings>();
        }

        public override string SettingsCategory()
        {
            return "Reasonable Raids";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Rect viewRect = new Rect(0f, 0f, inRect.width - 20f, Mathf.Max(contentHeight, inRect.height));
            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);
            // Without this, everything that doesn't fit goes to a second column
            Listing_Standard listing = new Listing_Standard { maxOneColumn = true };
            listing.Begin(viewRect);
            listing.CheckboxLabeled("ReasonableRaids.Settings.HumanShortcuts".Translate(), ref Settings.humanShortcuts, "ReasonableRaids.Settings.HumanShortcuts.Help".Translate());
            listing.CheckboxLabeled("ReasonableRaids.Settings.MechanoidShortcuts".Translate(), ref Settings.mechanoidShortcuts, "ReasonableRaids.Settings.MechanoidShortcuts.Help".Translate());
            listing.CheckboxLabeled("ReasonableRaids.Settings.ShipTakeover".Translate(), ref Settings.shipTakeover, "ReasonableRaids.Settings.ShipTakeover.Help".Translate());
            listing.GapLine();

            DoRaidTypes(listing);

            contentHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();
        }

        /// <summary>Lists every raid goal there is, so other mods only have to add a def.</summary>
        private void DoRaidTypes(Listing_Standard listing)
        {
            listing.Label("ReasonableRaids.Settings.RaidTypes".Translate());
            // Grouping keeps the order in which the mods are loaded
            foreach (IGrouping<ModContentPack, RaidGoalDef> goals in DefDatabase<RaidGoalDef>.AllDefsListForReading.GroupBy(goal => goal.modContentPack))
            {
                if (goals.Key != null && goals.Key != Content)
                {
                    listing.Gap();
                    listing.Label("ReasonableRaids.Settings.RaidTypesFrom".Translate(goals.Key.Name));
                }
                foreach (RaidGoalDef goal in goals)
                {
                    float chance = Settings.ChanceOf(goal);
                    string label = "ReasonableRaids.Settings.RaidType".Translate(goal.LabelCap, chance > 0f ? chance.ToStringPercent() : "ReasonableRaids.Settings.Never".Translate().Resolve());
                    float chosen = listing.SliderLabeled(label, chance, 0f, 1f, tooltip: goal.description);
                    // In steps of 5%
                    Settings.SetChanceOf(goal, Mathf.Round(chosen * 20f) / 20f);
                }
            }

            listing.Gap();
            if (listing.ButtonText("ReasonableRaids.Settings.ResetChances".Translate(), widthPct: 0.35f))
            {
                Settings.ResetChances();
            }
        }
    }
}
