using Verse;

namespace Rokk.ReasonableRaids.Compat.VFESettlers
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
