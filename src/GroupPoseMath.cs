using Unity.Mathematics;
namespace GizmoXYZ {
internal static class GroupPoseMath {
    internal static float3 Offset(float3 position,float3 anchor,quaternion frame)=>math.mul(math.inverse(frame),position-anchor);
    internal static quaternion Relative(quaternion rotation,quaternion frame)=>math.mul(math.inverse(frame),rotation);
    internal static float3 Position(float3 anchor,quaternion frame,float3 offset)=>anchor+math.mul(frame,offset);
    internal static quaternion Rotation(quaternion frame,quaternion relative)=>math.normalize(math.mul(frame,relative));
}
}
