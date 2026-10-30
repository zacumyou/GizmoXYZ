using GizmoXYZ;
using Unity.Entities;
using Unity.Mathematics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
int checks=0;
HookLoadingTests.Run((ok,name)=>{checks++;if(!ok)throw new Exception(name);});
void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
var tool=new MoveIt.Tool.MoveItToolSystem();
Check(!MoveItInterop.Available(null),"absent tool");
Check(!MoveItInterop.Available(new Game.Tools.ToolBaseSystem()),"other tool");
Check(!MoveItInterop.Available(tool),"empty selection");
tool.Selection.Entities.Add(new Entity{Index=9,Version=1});
tool.Selection.Entities.Add(new Entity{Index=2,Version=4});
Check(MoveItInterop.Available(tool),"active selection");
var snapshot=MoveItInterop.Snapshot(tool);tool.Selection.Entities.Clear();
Check(snapshot.Length==2&&snapshot[0].Index==2&&snapshot[1].Index==9,"stable independent selection snapshot");
tool.Selection.Entities.Add(new Entity{Index=1,Version=1});tool.Enabled=false;
Check(!MoveItInterop.Available(tool),"installed but inactive");tool.Enabled=true;
tool.MITState="DrawingSelection";Check(!MoveItInterop.Available(tool),"marquee not interrupted");
tool.MITState="ApplyButtonHeld";Check(!MoveItInterop.Available(tool),"mouse move not interrupted");
tool.MITState="Default";tool.IsManipulating=true;Check(!MoveItInterop.Available(tool),"control points excluded");
var frame=quaternion.EulerXYZ(.3f,.8f,-.2f);var anchor=new float3(10,20,30);
var a=new float3(13,22,28);var b=new float3(4,25,31);var orientation=quaternion.EulerXYZ(.1f,-.5f,.7f);
var offsetA=GroupPoseMath.Offset(a,anchor,frame);var offsetB=GroupPoseMath.Offset(b,anchor,frame);
var relative=GroupPoseMath.Relative(orientation,frame);
Check(math.distance(GroupPoseMath.Position(anchor,frame,offsetA),a)<.0001f,"entry has no positional jump");
Check(math.abs(math.dot(GroupPoseMath.Rotation(frame,relative).value,orientation.value))>.99999f,"entry has no rotational jump");
var rotated=quaternion.EulerXYZ(1.1f,.2f,-.9f);var moved=new float3(-100,80,10);
Check(math.abs(math.distance(GroupPoseMath.Position(moved,rotated,offsetA),GroupPoseMath.Position(moved,rotated,offsetB))-math.distance(a,b))<.0001f,"XYZ rotation preserves group spacing");
foreach(var path in args){
 using var stream=File.OpenRead(path);using var pe=new PEReader(stream);var md=pe.GetMetadataReader();
 var type=md.TypeDefinitions.Select(h=>md.GetTypeDefinition(h)).Single(t=>md.GetString(t.Namespace)=="MoveIt.Tool"&&(md.GetString(t.Name)=="MIT"||md.GetString(t.Name)=="MoveItToolSystem"));
 var properties=type.GetProperties().Select(h=>md.GetString(md.GetPropertyDefinition(h).Name)).ToHashSet();
 Check(new[]{"Selection","MITState","IsManipulating"}.All(properties.Contains),"installed MIT contract");
 var selection=md.TypeDefinitions.Select(h=>md.GetTypeDefinition(h)).Single(t=>md.GetString(t.Namespace)=="MoveIt.Selection"&&md.GetString(t.Name)=="SelectionBase");
 var props=selection.GetProperties().Select(h=>md.GetString(md.GetPropertyDefinition(h).Name)).ToHashSet();
 Check(props.Contains("Entities")&&props.Contains("Count"),"installed Selection contract");
}
Console.WriteLine($"PASS: {checks} Move It adapter/group checks");
namespace Game.Tools {public class ToolBaseSystem {public bool Enabled=true;}}
namespace Unity.Entities {public struct Entity {public int Index,Version;}}
namespace GizmoXYZ {internal static class Diagnostics {internal static int Failures; internal static void Failure(string name,Exception e){Failures++;} internal static void Event(string name,string detail){}}}
namespace MoveIt.Tool {
 public class SelectionBase {public HashSet<Entity> Entities {get;}=new();public int Count=>Entities.Count;}
 public class MoveItToolSystem:Game.Tools.ToolBaseSystem {public SelectionBase Selection {get;}=new();public string MITState {get;set;}="Default";public bool IsManipulating {get;set;} protected Unity.Jobs.JobHandle OnUpdate(Unity.Jobs.JobHandle deps)=>deps;}
}
