using Verse;

namespace Rokk.ReasonableRaids
{
    public class Settings : ModSettings
    {
        /// <summary>Whether raiders with a target break through walls if the way around is too long.</summary>
        public bool humanShortcuts = true;
        public bool mechanoidShortcuts = true;

        public bool AllowsShortcutsFor(Pawn raider)
        {
            return raider.RaceProps.IsMechanoid ? mechanoidShortcuts : humanShortcuts;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref humanShortcuts, "humanShortcuts", true);
            Scribe_Values.Look(ref mechanoidShortcuts, "mechanoidShortcuts", true);
        }
    }
}
