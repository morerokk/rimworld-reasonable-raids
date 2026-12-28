using Verse;

namespace Rokk.ReasonableRaids.Compat.Rimatomics
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            Core.Harmony.PatchAll(typeof(Initializer).Assembly);
        }
    }
}
