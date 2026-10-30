using Game.Tools;
using Unity.Entities;
using Unity.Mathematics;
namespace GizmoXYZ {
public partial class GizmoSession {
    private int snapIndex,nextCommit;
    private bool nextQueued;
    internal bool AwaitingNext {get;private set;}
    internal bool NextAvailable=>Held&&Editing&&!EditorSubObject&&!MoveItGroup&&!CopyGroup;
    private bool confirmNext;
    internal bool ConfirmNext=>NextAvailable&&confirmNext;
    internal double SnapStep=>MoveSnap.Steps[snapIndex];
    private void RequestNext(){
        if(nextQueued||!NextAvailable||!ConfirmReady||editVerify>0)return;
        if(math.distancesq(Position,editBaseline.m_Position)<.000001f&&math.abs(math.dot(Rotation.value,editBaseline.m_Rotation.value))>.99999f){BeginNextSelection();return;}
        nextCommit=Placed+1;nextQueued=true;confirm=true;
    }
    private void BeginNextSelection(){
        Release("confirmed; select next object");
        World.GetOrCreateSystemManaged<ToolSystem>().selected=Entity.Null;
        AwaitingNext=true;
    }
    internal void TickNextSelection(){
        if(nextQueued&&Placed>=nextCommit&&!applying&&editVerify==0){BeginNextSelection();return;}
        if(!AwaitingNext)return;
        var tools=World.GetOrCreateSystemManaged<ToolSystem>();
        if(!(tools.activeTool is DefaultToolSystem)){AwaitingNext=false;return;}
        var input=Game.Input.InputManager.instance;
        if(!UnityEngine.Application.isFocused||input.hasInputFieldFocus||input.overlayActive)return;
        if(EditorInput.Pressed("Cancel")){AwaitingNext=false;return;}
        if(tools.selected==Entity.Null||!CanEdit(tools.selected))return;
        AwaitingNext=false;EditSelected();
    }
}
}
