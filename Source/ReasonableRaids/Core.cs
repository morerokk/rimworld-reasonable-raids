using HarmonyLib;
using Verse;

namespace Rokk.ReasonableRaids
{
    public class Core : Mod
    {
        internal static Harmony Harmony;

        public Core(ModContentPack content) : base(content)
        {
            Harmony = new Harmony("rokk.reasonableraids");
        }
    }
}
