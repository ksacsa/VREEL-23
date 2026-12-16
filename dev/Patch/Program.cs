using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
var src=args[0];var dst=args[1];
var deps=JsonNode.Parse(File.ReadAllText(Path.Combine(src,"VREEL.deps.json")))!;
var t=deps["targets"]![deps["runtimeTarget"]!["name"]!.ToString()]!;
foreach(var (name,lib,cls,hash) in new[]{("Vreel.Core","Fix","LibraryExtras","7a2379b140c9ae0d08c528f293b1c0f3651e3b8b94c5f376a068ea871f1392c7"),("VREEL","Soft","MainWindow","074bc428d1d759fbacc3368bbab83bdafba233413b365d4438c576b60f5bbf66")}){
 var file=Path.Combine(src,name+".dll");
 if(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)))!=hash)throw new Exception("Unsupported binary "+name);
 var path="Vreel."+lib;
 using var m=ModuleDefinition.ReadModule(file);
 using var h=ModuleDefinition.ReadModule(Path.Combine(dst,path+".dll"));
 var typ=m.Types.Single(x=>x.Name==cls);
 MethodDefinition Get(string method)=>typ.Methods.Single(x=>x.Name==method);
 MethodReference Hook(string key)=>m.ImportReference(h.Types.Single(x=>x.Name==lib).Methods.Single(x=>x.Name==key));
 void Swap(string method,string key,int n){
  var a=Get(method);a.Body=new MethodBody(a);var il=a.Body.GetILProcessor();
  foreach(var op in new[]{OpCodes.Ldarg_0,OpCodes.Ldarg_1,OpCodes.Ldarg_2}.Take(n))il.Emit(op);
  il.Emit(OpCodes.Call,Hook(key));il.Emit(OpCodes.Ret);
 }
 void End(string method,string key,bool self=false){
  var a=Get(method);var il=a.Body.GetILProcessor();
  foreach(var r in a.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret).ToArray()){
   r.OpCode=self?OpCodes.Ldarg_0:OpCodes.Nop;
   var call=Instruction.Create(OpCodes.Call,Hook(key));il.InsertAfter(r,call);il.InsertAfter(call,Instruction.Create(OpCodes.Ret));
  }
 }
 if(lib=="Fix"){
  Swap("SameTarget","Same",2);Swap("SeedSites","Seed",1);End("ScanSteam","Filter");
  typ=m.Types.Single(x=>x.Name=="LibraryStore");End("Read","Read");
  var il=Get("Write").Body.GetILProcessor();var start=il.Body.Instructions.First();
  il.InsertBefore(start,Instruction.Create(OpCodes.Ldarg_1));il.InsertBefore(start,Instruction.Create(OpCodes.Call,Hook("Unique")));
 }else{
  End(".ctor","Attach",true);End("ApplyAppearance","Paint",true);End("RefreshOverview","Home",true);End("RefreshLibrary","Filtered",true);
  Swap("Hover","Hover",2);Swap("ApplyGlass","Glass",1);
  foreach(var a in m.GetTypes().Where(z=>z.Name=="MainWindow"||z.DeclaringType?.Name=="MainWindow").SelectMany(z=>z.Methods).Where(a=>a.HasBody)){
   foreach(var i in a.Body.Instructions){
    if(i.OpCode==OpCodes.Ldc_R8&&a.Name.Contains("Page")&&a.Name.Contains("b__")){
     if((double)i.Operand==12)i.Operand=5d;
     if((double)i.Operand==0.3)i.Operand=.76d;
    }
    if(i.OpCode==OpCodes.Ldc_R8&&a.Name=="ButtonMotion"&&(double)i.Operand==.85)i.Operand=.97d;
    if(i.OpCode==OpCodes.Ldstr)i.Operand=(string)i.Operand switch{
     "Стеклянный фон (акрил Windows 11, тонировка Windows 10)"=>"Aero Glass   ·   акрил в Windows 11, тонировка в других версиях",
     "Твой VREEL. Твой стиль."=>"Внешний вид",
     "Оформление, островок и поведение — каждый в своём разделе."=>"Выбери раздел. Изменения сохраняются автоматически.",
     "Открыть библиотеку  ↗"=>"Открыть игры","Подключить Android  ↗"=>"Подключить Android",
     "Недавно запускал"=>"Недавние",_=>i.Operand};
   }
  }
 }
 m.Write(Path.Combine(dst,name+".dll"));
 var id=path+"/1.0.0";
 t[name+(lib=="Fix"?"/1.0.0":"/8.4.0")]!["dependencies"]??=new JsonObject();
 t[name+(lib=="Fix"?"/1.0.0":"/8.4.0")]!["dependencies"]![path]="1.0.0";
 t[id]=new JsonObject{["runtime"]=new JsonObject{[path+".dll"]=new JsonObject()}};
 deps["libraries"]![id]=new JsonObject{["type"]="project",["serviceable"]=false,["sha512"]=""};
}
File.WriteAllText(Path.Combine(dst,"VREEL.deps.json"),deps.ToJsonString());
