using HarmonyLib;
using Verse;

namespace Rokk.ReasonableRaids
{
    public class Core : Mod
    {
        public static Harmony Harmony { get; private set; }

        public Core(ModContentPack content) : base(content)
        {
            Harmony = new Harmony("rokk.reasonableraids");
        }
    }
}
