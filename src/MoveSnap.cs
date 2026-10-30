using System;
namespace GizmoXYZ {
internal static class MoveSnap {
    internal static readonly double[] Steps={0,.1,.5,1,5};
    internal static double Apply(double distance,double step)=>step<=0?distance:Math.Round(distance/step,MidpointRounding.AwayFromZero)*step;
}
}
