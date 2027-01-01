// Copie les DLL de lib/ avec leurs evenements et methodes virtuelles rendus publics.
// Avec -simple en premier, pour Extremes.cs et Anciennes.cs : une relation ne fait que changer de chiffre, et aucun objet n'en porte un autre.
// Sans cela, le jeu entier serait necessaire, et le temps mesure serait surtout celui du banc.
using System; using Mono.Cecil; using Mono.Cecil.Cil;
class P{ static void Main(string[] a){ bool simple=a.Length>0&&a[0]=="-simple"; var r=new DefaultAssemblyResolver(); r.AddSearchDirectory("lib"); r.AddSearchDirectory("/usr/lib/mono/4.5");
 foreach(var f in a){ if(f=="-simple") continue; var m=ModuleDefinition.ReadModule("lib/"+f+".dll",new ReaderParameters{AssemblyResolver=r}); int n=0;
  foreach(var t in m.GetTypes()) foreach(var x in t.Methods){ if(!x.IsPublic&&(x.Name.StartsWith("add_")||x.Name.StartsWith("remove_")||(x.IsVirtual&&!x.Name.Contains(".")))){ x.IsPublic=true; n++; }
   if(simple&&t.FullName=="Sims3.Gameplay.Socializing.LongTermRelationship"&&x.Name=="UpdateLiking"&&x.Parameters.Count==1) Simplify(m,t,x);
   if(simple&&t.FullName=="Sims3.Gameplay.Abstracts.GameObject"&&x.Name=="get_Parent"){ x.Body=new MethodBody(x); var il=x.Body.GetILProcessor(); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ret); } }
  m.Write(f+".dll"); Console.WriteLine(f+" "+n);} }
 // mLiking = Max(-100, Min(100, mLiking + change))
 static void Simplify(ModuleDefinition m,TypeDefinition t,MethodDefinition x){ FieldReference liking=null; foreach(var f in t.Fields) if(f.Name=="mLiking") liking=f;
  var two=new[]{typeof(float),typeof(float)}; x.Body=new MethodBody(x); var il=x.Body.GetILProcessor();
  il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldc_R4,-100f); il.Emit(OpCodes.Ldc_R4,100f); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld,liking); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Add);
  il.Emit(OpCodes.Call,m.ImportReference(typeof(Math).GetMethod("Min",two))); il.Emit(OpCodes.Call,m.ImportReference(typeof(Math).GetMethod("Max",two))); il.Emit(OpCodes.Stfld,liking); il.Emit(OpCodes.Ret); } }
