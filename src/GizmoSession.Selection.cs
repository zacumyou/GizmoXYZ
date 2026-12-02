using Game.Common;
using Game.Tools;
using Unity.Entities;
using Unity.Mathematics;
using Transform=Game.Objects.Transform;
namespace GizmoXYZ {
public partial class GizmoSession {
    private bool repeatAvailable,repeatRunning,repeatContinuing;
    private int repeatCount=1,repeatRemaining;
    private float repeatSpacing=5;
    private float3 repeatDelta;
    private float3 RepeatDirection()=>math.normalizesafe(Position-editBaseline.m_Position,math.mul(Rotation,new float3(1,0,0)));
    internal string RepeatState=>repeatAvailable ? repeatCount+","+repeatSpacing.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
    internal string RepeatLines(){
        if(!repeatAvailable || repeatCount<2 || repeatRunning)return "";
        var cam=UnityEngine.Camera.main;
        if(cam==null)return "";
        var lines=new System.Text.StringBuilder();
        var step=RepeatDirection()*repeatSpacing;
        var points=new UnityEngine.Vector3[8];
        for(int n=1;n<repeatCount;n++){
            for(int i=0;i<8;i++){
                var local=new float3((i&1)==0?pivotMin.x:pivotMax.x,(i&2)==0?pivotMin.y:pivotMax.y,(i&4)==0?pivotMin.z:pivotMax.z);
                points[i]=cam.WorldToViewportPoint(Position+n*step+math.mul(Rotation,local));
            }
            for(int i=0;i<8;i++)for(int bit=1;bit<=4;bit*=2){
                if((i&bit)!=0)continue;
                var a=points[i];var b=points[i|bit];
                if(a.z<=cam.nearClipPlane || b.z<=cam.nearClipPlane)continue;
                lines.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"M{0:F2} {1:F2}L{2:F2} {3:F2}",100*a.x,100*(1-a.y),100*b.x,100*(1-b.y));
            }
        }
        return lines.ToString();
    }
    internal int CopyMode {
        get {
            if(!Held || EditorSubObject || CopyGroup && !MoveItGroup)return 0;
            if(MoveItGroup)return World.GetExistingSystemManaged<GizmoMoveItTool>().Duplicate ? 2 : 1;
            if(NativeSelection)return repeatAvailable ? 2 : 1;
            return Editing ? 1 : 0;
        }
    }
    private void ToggleCopyMode(){
        int mode=CopyMode;
        if(mode==0 || Axis>=0 || applying || confirm || cancel || nextQueued || editVerify>0 || repeatRunning)return;
        bool duplicate=mode==1;
        if(MoveItGroup){
            var group=World.GetExistingSystemManaged<GizmoMoveItTool>();
            if(!group.SourcesUnchanged())return;
            foreach(var item in group.Items)
                if(EditRejection(item.Source,duplicate)!="")return;
            group.ClearPreview();
            group.Duplicate=duplicate;
            if(!duplicate){Position=group.Anchor;Rotation=group.Frame;}
            dirty=true;CanPlace=false;previewFrames=0;nextBuild=0;
            return;
        }
        var source=duplicate ? Edited : World.GetExistingSystemManaged<GizmoSelectionTool>().Source;
        if(duplicate){
            if(!CanDuplicate(source))return;
            var position=Position;
            var rotation=Rotation;
            BeginNativeSelection(source,true);
            Position=position;
            Rotation=rotation;
        }else if(CanEdit(source)){
            BeginSelectedEdit(source);
        }
    }
    internal bool NativeSelection {get;private set;}
    private void BeginNativeSelection(Entity source,bool duplicate){
        Release("begin selected native operation");
        var tools=World.GetOrCreateSystemManaged<ToolSystem>();var tool=World.GetOrCreateSystemManaged<GizmoSelectionTool>();
        repeatAvailable=duplicate;
        tool.Capture(source,duplicate);tools.activeTool=tool;
        var t=EntityManager.GetComponentData<Transform>(source);editBaseline=t;
        Position=builtPosition=t.m_Position;Rotation=t.m_Rotation;PreviewPrefab=tool.Prefab;
        Edited=duplicate?Entity.Null:source;NativeSelection=true;Held=true;Target=null;
        Axis=-1;Placed=0;confirm=cancel=applying=false;dirty=true;nextBuild=0;CanPlace=false;pending=Entity.Null;
        ResetPivot();tools.selected=Entity.Null;
        Diagnostics.Event("selection.begin",$"source={source} duplicate={duplicate} building={EntityManager.HasComponent<Game.Buildings.Building>(source)} position={Position}");
    }
    internal void TickNativeSelection(GizmoSelectionTool tool){
        if(!Held||!NativeSelection)return;
        // Once Apply was sent, resolve its result before allowing cancellation or another Enter.
        if(applying){
            verifyFrames++;
            var result=tool.Duplicate?pending:Edited;
            if(verifyFrames>=2&&tool.Exact(result)&&!EntityManager.HasComponent<Temp>(result)){
                if(tool.Duplicate){tool.ApplyAppearance(result);AnarchyInterop.ApplyPlacementProtection(World,new[]{result});}
                else{editBaseline=EntityManager.GetComponentData<Transform>(result);AnarchyInterop.UpdateLock(EntityManager,result,editBaseline);}
                Placed++;PlayPlacementSound();applying=false;pending=Entity.Null;confirm=false;dirty=true;nextBuild=0;
                if(repeatRemaining>0 && !cancel){
                    Position+=repeatDelta;
                    repeatRemaining--;
                    repeatContinuing=true;
                } else if(repeatRunning){
                    repeatRunning=false;
                    repeatCount=1;
                }
                Diagnostics.Event("selection.verified",$"entity={result} duplicate={tool.Duplicate} count={Placed}");
            }else if(verifyFrames>=12){Diagnostics.Event("selection.unconfirmed",$"entity={result}");Release("native operation not verified; no retry");}
            return;
        }
        if(cancel){Release("selected operation cancelled");return;}
        if(!tool.Duplicate&&(!CanEdit(Edited)||!Unchanged(EntityManager.GetComponentData<Transform>(Edited)))){Release("selected building externally changed");return;}
        var input=Game.Input.InputManager.instance;
        if(!UnityEngine.Application.isFocused||input.hasInputFieldFocus||input.overlayActive){EndDrag("focus lost");confirm=false;return;}
        if(!repeatRunning)UpdateDrag();
        if(dirty&&(UnityEngine.Time.unscaledTime>=nextBuild||Axis<0||confirm)){
            tool.Preview(new Transform(Position,Rotation));dirty=false;CanPlace=false;builtPosition=Position;previewFrames=0;nextBuild=UnityEngine.Time.unscaledTime+1f/30f;return;
        }
        previewFrames++;Entity root=Entity.Null;CanPlace=previewFrames>2&&tool.Ready(out root);
        var validation=CanPlace?L10n.Message("GizmoXYZ.Text.197F92D58A"):L10n.Message("GizmoXYZ.Text.63304C6FAF");
        if(validation!=lastValidation){lastValidation=Status=validation;Diagnostics.Event("selection.validation",validation);}
        if(repeatContinuing){
            if(!CanPlace){
                if(previewFrames>=12)Release("repeat placement blocked");
                return;
            }
            repeatContinuing=false;
            confirm=true;
        }
        if(!confirm)return;confirm=false;
        if(!CanPlace){Diagnostics.Event("selection.rejected",validation);return;}
        if(!repeatRunning && repeatAvailable && repeatCount>1){
            repeatDelta=RepeatDirection()*repeatSpacing;
            repeatRemaining=repeatCount-1;
            repeatRunning=true;
        }
        EndDrag("native selection commit");pending=root;verifyFrames=0;applying=true;CanPlace=false;
        if(!tool.Duplicate)AnarchyInterop.EnsureLock(World,Edited,new Transform(Position,Rotation));
        tool.Commit();
        Diagnostics.Event("selection.commit",$"root={root} duplicate={tool.Duplicate} position={Position}");
    }
}
}

