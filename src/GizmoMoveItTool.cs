using Game;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using EditorContainer=Game.Tools.EditorContainer;
using Transform=Game.Objects.Transform;
namespace GizmoXYZ {
// Native definitions own building relocation and regenerate prefab children for copies.
public partial class GizmoMoveItTool:ObjectToolBaseSystem {
    internal sealed class Item {
        internal Entity Source,Prefab;
        internal Transform Baseline,Expected;
        internal RandomSeed Seed;
        internal PseudoRandomSeed? AppearanceSeed;
        internal Tree? Tree;
        internal Game.Rendering.CustomMeshColor[] Colors;
        internal EditorContainer? Container;
        internal float3 Offset;
        internal quaternion RelativeRotation;
    }
    internal readonly System.Collections.Generic.List<Item> Items=new System.Collections.Generic.List<Item>();
    private Item current;
    internal bool Duplicate,PreviewExists;
    internal float3 Anchor,BoundsMin,BoundsMax;
    internal quaternion Frame;
    private Entity Source=>current.Source;
    private Entity Prefab=>current.Prefab;
    private RandomSeed seed {get=>current.Seed;set=>current.Seed=value;}
    private PseudoRandomSeed? appearanceSeed {get=>current.AppearanceSeed;set=>current.AppearanceSeed=value;}
    private Tree? tree {get=>current.Tree;set=>current.Tree=value;}
    private Game.Rendering.CustomMeshColor[] colors {get=>current.Colors;set=>current.Colors=value;}
    private EditorContainer? container {get=>current.Container;set=>current.Container=value;}
    private Transform expected {get=>current.Expected;set=>current.Expected=value;}
    private EntityQuery allTemps;
    private readonly PreviewCleanup<Entity> cleanup=new PreviewCleanup<Entity>();
    private int pendingGeneration;
    public override string toolID=>"Gizmo XYZ Move It";
    public override PrefabBase GetPrefab()=>null;
    public override bool TrySetPrefab(PrefabBase prefab)=>false;
    protected override void OnCreate(){base.OnCreate();allTemps=GetEntityQuery(ComponentType.ReadOnly<Temp>(),ComponentType.Exclude<Deleted>());}
    private void CaptureItem(Entity source){
        current=new Item{Source=source,Prefab=EntityManager.GetComponentData<PrefabRef>(source).m_Prefab,Baseline=EntityManager.GetComponentData<Transform>(source)};
        Items.Add(current);seed=RandomSeed.Next();
        appearanceSeed=EntityManager.HasComponent<PseudoRandomSeed>(source)?EntityManager.GetComponentData<PseudoRandomSeed>(source):(PseudoRandomSeed?)null;
        tree=EntityManager.HasComponent<Tree>(source)?EntityManager.GetComponentData<Tree>(source):(Tree?)null;
        container=EntityManager.HasComponent<EditorContainer>(source)?EntityManager.GetComponentData<EditorContainer>(source):(EditorContainer?)null;
        colors=null;
        if(EntityManager.HasBuffer<Game.Rendering.CustomMeshColor>(source)&&EntityManager.IsComponentEnabled<Game.Rendering.CustomMeshColor>(source)){
            var buffer=EntityManager.GetBuffer<Game.Rendering.CustomMeshColor>(source,true);colors=new Game.Rendering.CustomMeshColor[buffer.Length];for(int i=0;i<buffer.Length;i++)colors[i]=buffer[i];
        }
    }
    internal void Capture(Entity[] sources,bool duplicate){
        Items.Clear();Duplicate=duplicate;
        foreach(var source in sources)CaptureItem(source);
        Frame=Items[0].Baseline.m_Rotation;
        Anchor=0;foreach(var item in Items)Anchor+=item.Baseline.m_Position;
        Anchor/=Items.Count;
        BoundsMin=new float3(float.MaxValue);BoundsMax=new float3(float.MinValue);
        foreach(var item in Items){
            item.Offset=GroupPoseMath.Offset(item.Baseline.m_Position,Anchor,Frame);
            item.RelativeRotation=GroupPoseMath.Relative(item.Baseline.m_Rotation,Frame);
            var lo=float3.zero;var hi=float3.zero;
            if(EntityManager.HasComponent<ObjectGeometryData>(item.Prefab)){var bounds=EntityManager.GetComponentData<ObjectGeometryData>(item.Prefab).m_Bounds;lo=bounds.min;hi=bounds.max;}
            for(int i=0;i<8;i++){
                var corner=new float3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z);
                var point=item.Offset+math.mul(item.RelativeRotation,corner);
                BoundsMin=math.min(BoundsMin,point);BoundsMax=math.max(BoundsMax,point);
            }
        }
    }
    internal bool SourcesUnchanged(){
        foreach(var item in Items){
            if(!EntityManager.Exists(item.Source)||EntityManager.HasComponent<Deleted>(item.Source)||!EntityManager.HasComponent<Transform>(item.Source)||!EntityManager.HasComponent<PrefabRef>(item.Source)||EntityManager.GetComponentData<PrefabRef>(item.Source).m_Prefab!=item.Prefab)return false;
            var pose=EntityManager.GetComponentData<Transform>(item.Source);
            if(math.distancesq(pose.m_Position,item.Baseline.m_Position)>.000001f||math.abs(math.dot(pose.m_Rotation.value,item.Baseline.m_Rotation.value))<.99999f)return false;
        }
        return true;
    }
    internal void AcceptBaselines(){foreach(var item in Items)item.Baseline=EntityManager.GetComponentData<Transform>(item.Source);}
    protected override void OnStartRunning(){base.OnStartRunning();AnarchyInterop.Register(this);}
    protected override JobHandle OnUpdate(JobHandle deps){
        deps.Complete();applyMode=ApplyMode.None;
        try{World.GetOrCreateSystemManaged<GizmoSession>().TickMoveIt(this);}
        catch(System.Exception e){Diagnostics.Failure("selection.tick.failed",e);World.GetOrCreateSystemManaged<GizmoSession>().Release("selection exception");}
        return default;
    }
    internal void Preview(Transform pose){
        DestroyDefinitions(GetDefinitionQuery(),m_ToolOutputBarrier,default).Complete();applyMode=ApplyMode.Clear;
        pendingGeneration=cleanup.Begin();
        PreviewExists=true;
        foreach(var item in Items){
        current=item;
        var itemPose=new Transform(GroupPoseMath.Position(pose.m_Position,pose.m_Rotation,item.Offset),GroupPoseMath.Rotation(pose.m_Rotation,item.RelativeRotation));
        expected=itemPose;
        var terrain=m_TerrainSystem.GetHeightData();var city=World.GetOrCreateSystemManaged<Game.City.CityConfigurationSystem>();
        using(var points=new NativeList<ControlPoint>(1,Allocator.TempJob)){
            points.Add(new ControlPoint{m_Position=itemPose.m_Position,m_HitPosition=itemPose.m_Position,m_Rotation=itemPose.m_Rotation,m_Elevation=itemPose.m_Position.y-TerrainUtils.SampleHeight(ref terrain,itemPose.m_Position)});
            CreateDefinitions(Prefab,container?.m_Prefab??Entity.Null,Entity.Null,Entity.Null,Duplicate?Entity.Null:Source,Entity.Null,city.defaultTheme,
                points,default,m_ToolSystem.actionMode.IsEditor(),city.leftHandTraffic,false,false,0,0,1,0,0,seed,Snap.None,Game.Tools.AgeMask.Mature,false,default(PlacementOverrides),default).Complete();
        }
    }
    }
    internal bool Prepare(ref CreationDefinition c,ref ObjectDefinition d){
        foreach(var item in Items){current=item;if(PrepareItem(ref c,ref d))return true;}return false;
    }
    private bool PrepareItem(ref CreationDefinition c,ref ObjectDefinition d){
        if(!PreviewExists||c.m_Prefab!=Prefab||c.m_Original!=(Duplicate?Entity.Null:Source)||c.m_Owner!=Entity.Null||math.distancesq(d.m_Position,expected.m_Position)>.0001f)return false;
        d.m_ParentMesh=0;d.m_Rotation=expected.m_Rotation;d.m_LocalRotation=expected.m_Rotation;
        if(appearanceSeed.HasValue)c.m_RandomSeed=appearanceSeed.Value.m_Seed;
        if(Duplicate&&tree.HasValue){
            var value=tree.Value;
            switch(value.m_State&(TreeState.Teen|TreeState.Adult|TreeState.Elderly|TreeState.Dead)){
                case TreeState.Teen:d.m_Age=.1f+value.m_Growth/1706.6666f;break;
                case TreeState.Adult:d.m_Age=.25f+value.m_Growth/731.4286f;break;
                case TreeState.Elderly:d.m_Age=.6f+value.m_Growth/731.4286f;break;
                case TreeState.Dead:d.m_Age=.95f+value.m_Growth/5120f;break;
                default:d.m_Age=value.m_Growth/2560f;break;
            }
        }
        if(container.HasValue){c.m_SubPrefab=container.Value.m_Prefab;d.m_Scale=container.Value.m_Scale;d.m_Intensity=container.Value.m_Intensity;}
        return true;
    }
    internal bool Ready(out Entity[] roots){
        roots=new Entity[Items.Count];allTemps.CompleteDependency();
        using(var entities=allTemps.ToEntityArray(Allocator.Temp))foreach(var e in entities){
            var temp=EntityManager.GetComponentData<Temp>(e);
            if(Duplicate&&temp.m_Original!=Entity.Null&&(temp.m_Flags&(TempFlags.Delete|TempFlags.Modify|TempFlags.Replace))!=0)return false;
            for(int i=0;i<Items.Count;i++){
                current=Items[i];
                if(temp.m_Original!=(Duplicate?Entity.Null:Source)||!Exact(e))continue;
                if(Duplicate&&(temp.m_Flags&TempFlags.Create)==0)continue;
                if(EntityManager.HasComponent<Owner>(e)&&EntityManager.GetComponentData<Owner>(e).m_Owner!=Entity.Null)continue;
                if(roots[i]!=Entity.Null)return false;roots[i]=e;
                if(Duplicate)ApplyAppearance(e);
            }
        }
        var unique=new System.Collections.Generic.HashSet<Entity>();
        foreach(var root in roots)if(root==Entity.Null||!unique.Add(root))return false;
        m_ErrorQuery.CompleteDependency();return m_ErrorQuery.IsEmptyIgnoreFilter&&GetAllowApply();
    }
    internal bool Verify(Entity[] roots){
        if(roots==null||roots.Length!=Items.Count)return false;
        for(int i=0;i<Items.Count;i++){
            current=Items[i];var entity=roots[i];
            if(!Exact(entity)||EntityManager.HasComponent<Temp>(entity))return false;
        }
        return true;
    }
    internal void Finish(Entity[] roots){
        for(int i=0;i<Items.Count;i++){
            current=Items[i];
            if(Duplicate)ApplyAppearance(roots[i]);
            else AnarchyInterop.UpdateLock(EntityManager,roots[i],expected);
        }
    }
    internal void RestoreLocks(){
        if(Duplicate)return;
        foreach(var item in Items)if(EntityManager.Exists(item.Source)&&EntityManager.HasComponent<Transform>(item.Source))
            AnarchyInterop.UpdateLock(EntityManager,item.Source,EntityManager.GetComponentData<Transform>(item.Source));
    }
    internal void UpdateLocks(){if(!Duplicate)foreach(var item in Items)AnarchyInterop.EnsureLock(World,item.Source,item.Expected);}
    private bool Exact(Entity e){
        if(!EntityManager.Exists(e)||EntityManager.HasComponent<Deleted>(e)||!EntityManager.HasComponent<Transform>(e)||!EntityManager.HasComponent<PrefabRef>(e)||EntityManager.GetComponentData<PrefabRef>(e).m_Prefab!=Prefab)return false;
        var t=EntityManager.GetComponentData<Transform>(e);return math.distancesq(t.m_Position,expected.m_Position)<.0025f&&math.abs(math.dot(t.m_Rotation.value,expected.m_Rotation.value))>.9999f;
    }
    internal void Commit(){applyMode=ApplyMode.Apply;DestroyDefinitions(GetDefinitionQuery(),m_ToolOutputBarrier,default).Complete();PreviewExists=false;}
    internal void ClearPreview(){
        // Called by UIUpdate and OnStopRunning as well as ToolUpdate: no ECB here.
        applyMode=ApplyMode.Clear;PreviewExists=false;cleanup.Request();
        Diagnostics.Event("selection.cleanup.request","deferred to Modification1");
    }
    internal void ProcessDefinitions(EntityQuery generated){
        // ToolOutputBarrier has now played even if UI requested cancellation after the job.
        if(pendingGeneration!=0){
            generated.CompleteDependency();
            using(var entities=generated.ToEntityArray(Allocator.Temp))
                foreach(var entity in entities)cleanup.Track(entity,pendingGeneration);
            pendingGeneration=0;
        }
        var retired=cleanup.Drain(EntityManager.Exists);
        foreach(var entity in retired)EntityManager.DestroyEntity(entity);
        if(retired.Count>0)Diagnostics.Event("selection.cleanup.completed",$"definitions={retired.Count} phase=Modification1");
    }
    private void ApplyAppearance(Entity entity){
        if(tree.HasValue&&EntityManager.HasComponent<Tree>(entity))EntityManager.SetComponentData(entity,tree.Value);
        if(appearanceSeed.HasValue&&EntityManager.HasComponent<PseudoRandomSeed>(entity))EntityManager.SetComponentData(entity,appearanceSeed.Value);
        if(colors!=null&&EntityManager.HasBuffer<Game.Rendering.CustomMeshColor>(entity)){
            var buffer=EntityManager.GetBuffer<Game.Rendering.CustomMeshColor>(entity);buffer.Clear();foreach(var c in colors)buffer.Add(c);EntityManager.SetComponentEnabled<Game.Rendering.CustomMeshColor>(entity,true);
        }
    }
    protected override void OnStopRunning(){ClearPreview();World.GetOrCreateSystemManaged<GizmoSession>().Release("selection tool stopped");base.OnStopRunning();}
}
public partial class GizmoMoveItDefinitionSystem:GameSystemBase {
    private EntityQuery definitions,generated;
    protected override void OnCreate(){base.OnCreate();definitions=GetEntityQuery(ComponentType.ReadOnly<CreationDefinition>(),ComponentType.ReadWrite<ObjectDefinition>(),ComponentType.ReadOnly<Updated>(),ComponentType.Exclude<Deleted>());generated=GetEntityQuery(ComponentType.ReadOnly<CreationDefinition>(),ComponentType.ReadOnly<Updated>());}
    protected override void OnUpdate(){
        // Always drain, including when another tool is active. Include network/area definitions.
        Dependency.Complete();World.GetOrCreateSystemManaged<GizmoMoveItTool>().ProcessDefinitions(generated);
        var tool=World.GetOrCreateSystemManaged<ToolSystem>().activeTool as GizmoMoveItTool;if(tool==null||!tool.PreviewExists)return;
        Dependency.Complete();definitions.CompleteDependency();
        using(var entities=definitions.ToEntityArray(Allocator.Temp))foreach(var e in entities){
            if(EntityManager.HasComponent<OwnerDefinition>(e))continue;
            var c=EntityManager.GetComponentData<CreationDefinition>(e);var d=EntityManager.GetComponentData<ObjectDefinition>(e);
            if(tool.Prepare(ref c,ref d)){EntityManager.SetComponentData(e,c);EntityManager.SetComponentData(e,d);}
        }
    }
}
}


