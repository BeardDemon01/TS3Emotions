using System; using Mono.Cecil;
class P{ static void Main(string[] a){ var r=new DefaultAssemblyResolver(); r.AddSearchDirectory("lib"); r.AddSearchDirectory("/usr/lib/mono/4.5");
 foreach(var f in a){ var m=ModuleDefinition.ReadModule("lib/"+f+".dll",new ReaderParameters{AssemblyResolver=r}); int n=0;
  foreach(var t in m.GetTypes()) foreach(var x in t.Methods) if(!x.IsPublic&&(x.Name.StartsWith("add_")||x.Name.StartsWith("remove_")||(x.IsVirtual&&!x.Name.Contains(".")))){ x.IsPublic=true; n++; }
  m.Write(f+".dll"); Console.WriteLine(f+" "+n);} } }
