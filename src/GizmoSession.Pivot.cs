using Game.Prefabs;
using Unity.Mathematics;
namespace GizmoXYZ {
public partial class GizmoSession {
    internal int PivotIndex {get;private set;}=4;
    private float3 pivotMin,pivotMax;
    private float3 centerLocal;
    // The nine points lie on the object's local X/Z footprint, at origin height.
    private float3 RotationPivotLocal => PivotIndex==4?centerLocal:CopyGroup?math.mul(referenceRotation,PivotMath.RotationPoint(pivotMin,pivotMax,PivotIndex)):PivotMath.RotationPoint(pivotMin,pivotMax,PivotIndex);
    private void ResetPivot(){
        // Every new edit/placement/copy session starts in the object's coordinate frame.
        Local=true;
        PivotIndex=4;confirmGate.Reset();pivotMin=pivotMax=0;
        if(MoveItGroup){
            var group=World.GetExistingSystemManaged<GizmoMoveItTool>();pivotMin=group.BoundsMin;pivotMax=group.BoundsMax;
        }else if(CopyGroup){
            if(CopyGet(copyTool,"GizmoBoundsMin") is float3 lo)pivotMin=lo;
            if(CopyGet(copyTool,"GizmoBoundsMax") is float3 hi)pivotMax=hi;
        }else if(EntityManager.HasComponent<ObjectGeometryData>(PreviewPrefab)){
            var bounds=EntityManager.GetComponentData<ObjectGeometryData>(PreviewPrefab).m_Bounds;
            pivotMin=bounds.min;pivotMax=bounds.max;
        }
        centerLocal=PivotMath.Center(pivotMin,pivotMax);
        if(!math.all(math.isfinite(centerLocal)))centerLocal=0;
    }
    private void SelectPivot(int index){
        if(!RotateMode||index<0||index>8)return;
        EndDrag("pivot changed");PivotIndex=index;
        Diagnostics.Event("rotation.pivot",$"index={index} local={RotationPivotLocal} world={Pivot}");
    }
}
}
