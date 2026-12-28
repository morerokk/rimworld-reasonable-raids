using System.Reflection;
using HarmonyLib;

namespace Rokk.ReasonableRaids.Compat
{
    /// <summary>
    /// The mod Simple Warrants makes some raids hunt a colonist who has a warrant, and explains that in the raid's letter.
    /// </summary>
    internal static class SimpleWarrants
    {
        // Null if the mod isn't active
        private static readonly FieldInfo warrantToHunt = AccessTools.TypeByName("SimpleWarrants.RaidStrategyWorker_MakeLords_Patch") is System.Type type
            ? AccessTools.Field(type, "warrantToHunt")
            : null;

        /// <summary>Whether the raid that's being generated right now is after someone with a warrant.</summary>
        public static bool IsRaidForWarrant => warrantToHunt?.GetValue(null) != null;
    }
}
