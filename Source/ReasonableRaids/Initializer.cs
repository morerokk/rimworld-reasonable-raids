using Verse;

namespace Rokk.ReasonableRaids
{
    // Runs when the game is almost done loading, after defs are bound.
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            Core.Harmony.PatchAll(typeof(Initializer).Assembly);
            Log.Message("[Reasonable Raids] Loaded.");
        }
    }
}
