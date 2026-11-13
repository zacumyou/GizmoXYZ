using System;
using System.Reflection;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Tools;
using Game.UI.Editor;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Transform = Game.Objects.Transform;

namespace GizmoXYZ {
public partial class GizmoSession {
    private ObjectSubObjectInfo subObject;
    private PrefabBase subParent;
    private ObjectSubObjects subComponent;
    private int subIndex, subParentMesh, subGroup, subProbability;
    private ObjectPrefab subPrefab;
    private float3 subBaselinePosition, subWrittenPosition, subFramePosition;
    private quaternion subBaselineRotation, subWrittenRotation, subFrameRotation;
    private Entity subOwner;
    private Transform subOwnerPose;
    internal bool EditorSubObject => subObject != null;
    private static readonly FieldInfo InspectorParent = typeof(InspectorPanelSystem).GetField("m_ParentObject", BindingFlags.NonPublic|BindingFlags.Instance);

    internal static void CheckEditorContract() {
        var input=typeof(InspectorPanelSystem).GetMethod("HandleInput",BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null);
        if(InspectorParent?.FieldType!=typeof(object)||input==null||input.ReturnType!=typeof(void))
            throw new MissingMemberException("Editor inspector selection/input contract changed");
    }

    internal bool BeginEditorSubObject() {
        if (!World.GetOrCreateSystemManaged<ToolSystem>().actionMode.IsEditor()) return false;
        var inspector=World.GetOrCreateSystemManaged<InspectorPanelSystem>();
        if (!(inspector.selectedObject is ObjectSubObjectInfo info)) return false;
        // This selection must never fall through to editing its building root.
        var parentObject=InspectorParent?.GetValue(inspector);
        var parent=parentObject as PrefabBase ?? (parentObject as ComponentBase)?.prefab;
        if(parent==null || parent.isReadOnly || !parent.TryGet<ObjectSubObjects>(out var component) || component.m_SubObjects==null) return true;
        int index=Array.IndexOf(component.m_SubObjects,info);
        if(index<0 || info.m_Object==null) return true;
        var prefabs=World.GetOrCreateSystemManaged<PrefabSystem>();
        Entity candidate=Entity.Null;int candidates=0;
        var selected=World.GetOrCreateSystemManaged<ToolSystem>().selected;
        using(var query=EntityManager.CreateEntityQuery(ComponentType.ReadOnly<LocalTransformCache>(),ComponentType.ReadOnly<Owner>(),ComponentType.ReadOnly<Transform>(),ComponentType.ReadOnly<PrefabRef>(),ComponentType.Exclude<Deleted>(),ComponentType.Exclude<Temp>()))
        using(var entities=query.ToEntityArray(Allocator.Temp)) {
            foreach(var e in entities) {
                var owner=EntityManager.GetComponentData<Owner>(e).m_Owner;
                if(EntityManager.GetComponentData<LocalTransformCache>(e).m_PrefabSubIndex!=index || !EntityManager.HasComponent<PrefabRef>(owner) || !EntityManager.HasComponent<Transform>(owner))continue;
                if(EntityManager.GetComponentData<PrefabRef>(owner).m_Prefab!=prefabs.GetEntity(parent) || EntityManager.GetComponentData<PrefabRef>(e).m_Prefab!=prefabs.GetEntity(info.m_Object))continue;
                if(e==selected){candidate=e;candidates=1;break;}
                candidate=e;candidates++;
            }
        }
        if(candidates>1){Diagnostics.Event("editor.subobject.rejected","ambiguous prefab instances");return true;}
        if(candidate==Entity.Null){Diagnostics.Event("editor.subobject.rejected","no displayed sub object instance");return true;}
        var pose=EntityManager.GetComponentData<Transform>(candidate);
        Release("begin editor sub object");
        subObject=info;subParent=parent;subComponent=component;subIndex=index;
        subParentMesh=info.m_ParentMesh;subGroup=info.m_GroupIndex;subProbability=info.m_Probability;subPrefab=info.m_Object;
        subBaselinePosition=subWrittenPosition=info.m_Position;subBaselineRotation=subWrittenRotation=info.m_Rotation;
        // Derive the existing parent-mesh frame without changing its index or attachment.
        subFrameRotation=math.mul(pose.m_Rotation,math.inverse(info.m_Rotation));
        subFramePosition=pose.m_Position-math.mul(subFrameRotation,info.m_Position);
        subOwner=EntityManager.GetComponentData<Owner>(candidate).m_Owner;subOwnerPose=EntityManager.GetComponentData<Transform>(subOwner);
        Position=pose.m_Position;Rotation=pose.m_Rotation;PreviewPrefab=prefabs.GetEntity(info.m_Object);
        Edited=candidate;Held=true;NativeSelection=false;Target=null;Axis=-1;Placed=0;confirm=cancel=applying=false;dirty=false;CanPlace=true;ResetPivot();
        World.GetOrCreateSystemManaged<ToolSystem>().activeTool=World.GetOrCreateSystemManaged<GizmoEditTool>();
        Status=L10n.Message("GizmoXYZ.Text.C1B7F37D47");
        Diagnostics.Event("editor.subobject.begin",$"index={index} parentMesh={subParentMesh}");
        return true;
    }
    private bool SubObjectUnchanged() => subParent!=null && !subParent.isReadOnly && subComponent.m_SubObjects!=null && subIndex<subComponent.m_SubObjects.Length && ReferenceEquals(subComponent.m_SubObjects[subIndex],subObject)
        && subObject.m_ParentMesh==subParentMesh && subObject.m_GroupIndex==subGroup && subObject.m_Probability==subProbability && subObject.m_Object==subPrefab
        && subObject.m_Position.Equals(subWrittenPosition) && subObject.m_Rotation.Equals(subWrittenRotation);
    private void WriteSubObject(float3 position, quaternion rotation) {
        // Deliberately only these two fields: retain parent mesh, group, probability and prefab.
        subObject.m_Position=position;subObject.m_Rotation=rotation;
        subWrittenPosition=position;subWrittenRotation=rotation;
        World.GetOrCreateSystemManaged<EditorErrorPanelSystem>().OnPrefabModified();
        World.GetOrCreateSystemManaged<PrefabSystem>().UpdatePrefab(subParent);
        subParent.asset?.MarkDirty();
    }
    private void TickEditorSubObject() {
        if(!SubObjectUnchanged()){Release("sub object externally changed");return;}
        var selectedObject=World.GetOrCreateSystemManaged<InspectorPanelSystem>().selectedObject;
        if(selectedObject!=null && !ReferenceEquals(selectedObject,subObject)){Release("inspector selection changed");return;}
        if(!EntityManager.HasComponent<Transform>(subOwner) || !EntityManager.GetComponentData<Transform>(subOwner).Equals(subOwnerPose)){Release("sub object parent changed");return;}
        if(cancel){Release("sub object cancelled");return;}
        var input=Game.Input.InputManager.instance;
        if(!UnityEngine.Application.isFocused || input.hasInputFieldFocus || input.overlayActive){EndDrag("focus lost");confirm=false;return;}
        UpdateDrag();
        if(dirty && (Axis<0 || UnityEngine.Time.unscaledTime>=nextBuild)) {
            if(!math.all(math.isfinite(Position)) || !math.all(math.isfinite(Rotation.value))){Release("invalid sub object transform");return;}
            var inverse=math.inverse(subFrameRotation);
            WriteSubObject(math.mul(inverse,Position-subFramePosition),math.normalize(math.mul(inverse,Rotation)));
            dirty=false;nextBuild=UnityEngine.Time.unscaledTime+1f/30f;
        }
        CanPlace=!dirty;
        if(confirm && CanPlace){confirm=false;subBaselinePosition=subWrittenPosition;subBaselineRotation=subWrittenRotation;Placed++;Diagnostics.Event("editor.subobject.commit",$"index={subIndex} parentMesh={subParentMesh}");}
    }
    private void EndEditorSubObject() {
        if(subObject==null)return;
        if(SubObjectUnchanged() && (!subWrittenPosition.Equals(subBaselinePosition)||!subWrittenRotation.Equals(subBaselineRotation)))WriteSubObject(subBaselinePosition,subBaselineRotation);
        subObject=null;subParent=null;subComponent=null;
    }
}
}
