using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Tools;
using Unity.Entities;
namespace GizmoXYZ {
// Optional adapter: presence on disk or a subscription alone never activates integration.
internal static class MoveItInterop {
    private static Type cachedType;
    private static PropertyInfo selection,state,manipulating,entities,count;
    private static bool failed;
    internal static bool Active(ToolBaseSystem tool)=>tool!=null&&tool.Enabled&&(tool.GetType().FullName=="MoveIt.Tool.MIT"||tool.GetType().FullName=="MoveIt.Tool.MoveItToolSystem");
    internal static bool Available(ToolBaseSystem tool){
        if(!Active(tool))return false;
        try{
            var type=tool.GetType();
            if(cachedType!=type){
                cachedType=type;failed=false;
                selection=type.GetProperty("Selection");state=type.GetProperty("MITState");manipulating=type.GetProperty("IsManipulating");
                entities=selection?.PropertyType.GetProperty("Entities");count=selection?.PropertyType.GetProperty("Count");
            }
            if(failed||selection==null||state==null||manipulating==null||entities==null||count==null)return false;
            // Do not interrupt a mouse drag, marquee, or Move It's manipulation toolbox.
            if(state.GetValue(tool)?.ToString()!="Default"||!(manipulating.GetValue(tool) is bool manip)||manip)return false;
            if(type.GetProperty("Copying")?.GetValue(tool) is bool copying&&copying)return false;
            if(type.GetProperty("Deleting")?.GetValue(tool) is bool deleting&&deleting)return false;
            var value=selection.GetValue(tool);
            return value!=null&&count.GetValue(value) is int size&&size>0;
        }catch(Exception e){failed=true;Diagnostics.Failure("moveit.contract",e);return false;}
    }
    internal static Entity[] Snapshot(ToolBaseSystem tool){
        if(!Available(tool))return null;
        try{return ((IEnumerable<Entity>)entities.GetValue(selection.GetValue(tool))).Distinct().OrderBy(e=>e.Index).ThenBy(e=>e.Version).ToArray();}
        catch(Exception e){failed=true;Diagnostics.Failure("moveit.selection",e);return null;}
    }
}
}
