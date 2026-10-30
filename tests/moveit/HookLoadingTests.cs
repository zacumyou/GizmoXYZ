using System.Runtime.CompilerServices;
using System.Reflection;
using GizmoXYZ;
internal static class HookLoadingTests {
 internal static void Run(Action<bool,string> check){
  // Allocate exactly as the game's ModManager does: no constructor or field initializer.
  var mod=(Mod)RuntimeHelpers.GetUninitializedObject(typeof(Mod));
  var state=typeof(Mod).GetField("moveItHooks",BindingFlags.Instance|BindingFlags.NonPublic);
  check(state.GetValue(mod)==null,"uninitialized mod reproduces missing registration list");
  mod.InitializeMoveItHooks();mod.SetTestHarmony();Mod.Ready=true;
  check(state.GetValue(mod)!=null,"OnLoad initialization creates registration list");
  var tool=new MoveIt.Tool.MoveItToolSystem();FakeHarmony.Calls=0;
  for(int i=0;i<53;i++)Mod.ObserveMoveIt(tool);
  check(FakeHarmony.Calls==1,"53 UI updates register only one hook");
  check(Diagnostics.Failures==0,"constructor-bypass loading produces no errors");
  mod.InitializeMoveItHooks();state.SetValue(mod,null);FakeHarmony.Calls=0;
  Mod.ObserveMoveIt(tool);
  check(state.GetValue(mod)!=null&&FakeHarmony.Calls==1,"lazy fallback repairs missing state");
  mod.InitializeMoveItHooks();FakeHarmony.Throw=true;FakeHarmony.Calls=0;
  for(int i=0;i<53;i++)Mod.ObserveMoveIt(tool);
  check(FakeHarmony.Calls==1&&Diagnostics.Failures==1,"patch failure is contained and logged once");
  FakeHarmony.Throw=false;mod.InitializeMoveItHooks();Mod.ObserveMoveIt(tool);
  check(FakeHarmony.Calls==2,"new load resets failed registration state");
 }
}
namespace Unity.Jobs {public struct JobHandle {}}
namespace HarmonyLib {public sealed class HarmonyMethod {public HarmonyMethod(MethodInfo method){if(method==null)throw new Exception("missing prefix");}}}
namespace GizmoXYZ {
 public sealed partial class Mod {
  internal static bool Ready;
  private object harmony;
  private Type harmonyType;
  internal void SetTestHarmony(){harmony=new FakeHarmony();harmonyType=typeof(FakeHarmony);}
  private static void MoveItInputPrefix(){}
 }
 public sealed class FakeHarmony {
  internal static int Calls;
  internal static bool Throw;
  public void Patch(MethodInfo method,object prefix,object postfix,object transpiler,object finalizer){Calls++;if(Throw)throw new Exception("test patch failure");}
 }
}
