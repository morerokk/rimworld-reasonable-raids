using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rokk.ReasonableRaids.Escape
{
    /// <summary>
    /// The shuttle on its way to the dock. Looks like Odyssey's passenger shuttle landing, but stays where it was sent, even if
    /// that's in open space.
    /// </summary>
    public class RaiderShuttleIncoming : Skyfaller
    {
        private static readonly SimpleCurve angleCurve = new SimpleCurve { new CurvePoint(0f, 30f), new CurvePoint(1f, 0f) };

        protected override void SpawnThings()
        {
            foreach (Thing thing in innerContainer.ToList())
            {
                innerContainer.Remove(thing);
                GenSpawn.Spawn(thing, Position, Map, thing.Rotation, WipeMode.FullRefund);
            }
        }

        protected override void GetDrawPositionAndRotation(ref Vector3 drawLoc, out float extraRotation)
        {
            // North is the front of the shuttle, so these come in backwards from where they're facing
            bool horizontal = Rotation.IsHorizontal;
            angle = Rotation.Opposite.AsAngle + (horizontal ? angleCurve.Evaluate(TimeInAnimation) : 0f);
            extraRotation = horizontal ? def.skyfaller.rotationCurve.Evaluate(TimeInAnimation) : 0f;
            drawLoc.z += def.skyfaller.zPositionCurve.Evaluate(TimeInAnimation);
        }
    }

    /// <summary>Only for show, because the shuttle's contents are already gone.</summary>
    public class RaiderShuttleLeaving : Skyfaller
    {
        private static readonly SimpleCurve angleCurve = new SimpleCurve { new CurvePoint(0f, 0f), new CurvePoint(1f, 20f) };

        protected override void GetDrawPositionAndRotation(ref Vector3 drawLoc, out float extraRotation)
        {
            bool horizontal = Rotation.IsHorizontal;
            angle = Rotation.AsAngle - (horizontal ? angleCurve.Evaluate(TimeInAnimation) : 0f);
            extraRotation = horizontal ? def.skyfaller.rotationCurve.Evaluate(TimeInAnimation) : 0f;
            drawLoc.z += def.skyfaller.zPositionCurve.Evaluate(TimeInAnimation);
        }
    }
}
