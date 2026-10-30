using System;
using System.Linq;
using System.Reflection;
using Game.Tools;
using Unity.Jobs;
namespace GizmoXYZ {
public sealed partial class Mod {
    private static Mod instance;
    private System.Collections.Generic.HashSet<Type> moveItHooks;
    private bool moveItHookFailed;
    internal void InitializeMoveItHooks(){
        // ModManager allocates IMod without running constructors or field initializers.
        moveItHooks=new System.Collections.Generic.HashSet<Type>();moveItHookFailed=false;
        instance=this;
    }
    internal static void ObserveMoveIt(ToolBaseSystem tool){
        var owner=instance;
        if(!Ready||owner==null||owner.moveItHookFailed)return;
        try{
            if(!MoveItInterop.Active(tool))return;
            // IMod is allocated with FormatterServices.GetUninitializedObject by the game.
            // Keep a lazy guard as well as OnLoad initialization, inside the exception boundary.
            if(owner.moveItHooks==null)owner.moveItHooks=new System.Collections.Generic.HashSet<Type>();
            if(!owner.moveItHooks.Add(tool.GetType()))return;
            var method=tool.GetType().GetMethod("OnUpdate",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(JobHandle)},null);
            if(method==null)throw new MissingMethodException("Move It OnUpdate");
            var hm=owner.harmonyType.Assembly.GetType("HarmonyLib.HarmonyMethod",true);
            var prefix=Activator.CreateInstance(hm,typeof(Mod).GetMethod(nameof(MoveItInputPrefix),BindingFlags.Static|BindingFlags.NonPublic));
            var patch=owner.harmonyType.GetMethods().Single(m=>m.Name=="Patch"&&m.GetParameters().Length==5);
            patch.Invoke(owner.harmony,new object[]{method,prefix,null,null,null});
            Diagnostics.Event("moveit.input.hook",tool.GetType().FullName);
        }catch(Exception e){owner.moveItHookFailed=true;Diagnostics.Failure("moveit.input.hook.failed",e);}
    }
}
}
