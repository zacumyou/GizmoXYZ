using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Common;
using Game.Tools;
using Unity.Entities;
using Unity.Mathematics;
using Transform=Game.Objects.Transform;
namespace GizmoXYZ {
public partial class GizmoSession {
    internal bool MoveItGroup {get;private set;}
    private ToolBaseSystem moveItReturnTool;
    private Entity[] moveItPending;
    internal bool TryMoveIt(bool duplicate){
        var tools=World.GetOrCreateSystemManaged<ToolSystem>();
        if(!MoveItInterop.Active(tools.activeTool))return false;
        if(Held)return true;
        var sources=MoveItInterop.Snapshot(tools.activeTool);
        if(sources==null||sources.Length==0)return true;
        // Never silently drop unsupported members from a multi-selection.
        foreach(var source in sources){
            var rejection=EditRejection(source,duplicate);
            if(rejection!=""){Status=rejection;Diagnostics.Event("moveit.rejected",$"entity={source} reason={rejection}");return true;}
        }
        var previous=tools.activeTool;
        var tool=World.GetOrCreateSystemManaged<GizmoMoveItTool>();
        tool.Capture(sources,duplicate);
        Release("begin Move It selection");
        tools.activeTool=tool;moveItReturnTool=previous;
        MoveItGroup=true;Held=true;Target=null;Edited=Entity.Null;
        Position=builtPosition=tool.Anchor;Rotation=tool.Frame;PreviewPrefab=tool.Items[0].Prefab;
        Axis=-1;Placed=0;confirm=cancel=applying=false;dirty=true;nextBuild=0;CanPlace=false;moveItPending=null;
        ResetPivot();tools.selected=Entity.Null;
        Status=L10n.Message("GizmoXYZ.Text.C1B7F37D47");
        Diagnostics.Event("moveit.begin",$"count={sources.Length} duplicate={duplicate}");return true;
    }
    internal void TickMoveIt(GizmoMoveItTool tool){
        if(!Held||!MoveItGroup)return;
        if(applying){
            verifyFrames++;
            if(verifyFrames>=2&&tool.Verify(moveItPending)){
                tool.Finish(moveItPending);
                if(tool.Duplicate)AnarchyInterop.ApplyPlacementProtection(World,moveItPending);
                else tool.AcceptBaselines();
                Placed++;PlayPlacementSound();applying=false;moveItPending=null;confirm=false;dirty=true;nextBuild=0;
                Diagnostics.Event("moveit.verified",$"count={tool.Items.Count} duplicate={tool.Duplicate}");
            }else if(verifyFrames>=12){Release("Move It operation not verified; no retry");}
            return;
        }
        if(cancel){Release("Move It selection cancelled");return;}
        if(!tool.SourcesUnchanged()){Release("Move It source externally changed");return;}
        var input=Game.Input.InputManager.instance;
        if(!UnityEngine.Application.isFocused||input.hasInputFieldFocus||input.overlayActive){EndDrag("focus lost");confirm=false;return;}
        UpdateDrag();
        if(dirty&&(UnityEngine.Time.unscaledTime>=nextBuild||Axis<0||confirm)){
            tool.Preview(new Transform(Position,Rotation));dirty=false;CanPlace=false;builtPosition=Position;previewFrames=0;nextBuild=UnityEngine.Time.unscaledTime+1f/30f;return;
        }
        previewFrames++;Entity[] roots=null;CanPlace=previewFrames>2&&tool.Ready(out roots);
        Status=CanPlace?L10n.Message("GizmoXYZ.Text.197F92D58A"):L10n.Message("GizmoXYZ.Text.63304C6FAF");
        if(!confirm)return;confirm=false;if(!CanPlace)return;
        EndDrag("Move It group commit");moveItPending=tool.Duplicate?roots:tool.Items.Select(item=>item.Source).ToArray();verifyFrames=0;applying=true;CanPlace=false;
        tool.UpdateLocks();tool.Commit();
    }
    private void EndMoveIt(){
        if(!MoveItGroup)return;
        MoveItGroup=false;moveItPending=null;
        var tools=World.GetOrCreateSystemManaged<ToolSystem>();var tool=World.GetExistingSystemManaged<GizmoMoveItTool>();
        tool?.RestoreLocks();tool?.ClearPreview();
        var returnTool=moveItReturnTool;moveItReturnTool=null;
        if(tools.activeTool==tool)tools.activeTool=returnTool??World.GetOrCreateSystemManaged<DefaultToolSystem>();
    }
}
}
