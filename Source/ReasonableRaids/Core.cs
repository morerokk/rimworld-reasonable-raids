using HarmonyLib;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids
{
    public class Core : Mod
    {
        public static Harmony Harmony { get; private set; }
        public static Settings Settings { get; private set; }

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
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("ReasonableRaids.Settings.HumanShortcuts".Translate(), ref Settings.humanShortcuts, "ReasonableRaids.Settings.HumanShortcuts.Help".Translate());
            listing.CheckboxLabeled("ReasonableRaids.Settings.MechanoidShortcuts".Translate(), ref Settings.mechanoidShortcuts, "ReasonableRaids.Settings.MechanoidShortcuts.Help".Translate());
            listing.End();
        }
    }
}
