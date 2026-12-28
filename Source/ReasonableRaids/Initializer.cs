using Verse;

namespace Rokk.ReasonableRaids
{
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
