// Ce que le mod laisse dans une sauvegarde : tous ses champs [PersistableStatic], lus par reflexion.
// Ne touche a aucune classe du mod par son nom, sauf Store : se compile aussi avec le code des anciennes versions.
// SaveWriter <fichier> : remplit chaque champ d'une valeur, et l'ecrit (lancer.sh le compile avec chaque release).
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Runtime.Serialization; using System.Text;
public static class Save {
  const BindingFlags A = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
  public static readonly Assembly Mod = typeof(EmotionsTS3.Store).Assembly;
  // Leurs nombres sont dans les sauvegardes : un nom ne doit jamais changer de valeur.
  public static readonly string[] Enums = { "MemoryKind", "RumorKind", "Emotion", "MemoryNature", "WishKind", "Pace", "Attracted", "LoveStyle", "TasteTalk", "TalkMode", "FeudStage" };
  public static readonly string[] Enums = { "MemoryKind", "RumorKind", "Emotion", "MemoryNature", "WishKind", "Pace", "Attracted", "LoveStyle", "TasteTalk", "TalkMode", "GriefStage" };
  public static readonly List<string> Lost = new List<string>(); // ce que la version qui lit ne sait pas reprendre

  public static List<FieldInfo> Roots() {
    var found = new List<FieldInfo>();
    foreach (var t in Mod.GetTypes()) if (t.Namespace == "EmotionsTS3") foreach (var f in t.GetFields(A)) if (f.IsStatic && Marked(f.GetCustomAttributes(false), "PersistableStaticAttribute")) found.Add(f);
    return found;
  }
  static bool Marked(object[] attributes, string name) { foreach (var a in attributes) if (a.GetType().Name == name) return true; return false; }
  static List<FieldInfo> Fields(Type t) { var l = new List<FieldInfo>(); foreach (var f in t.GetFields(A)) if (!f.IsStatic) l.Add(f); l.Sort((x, y) => string.CompareOrdinal(x.Name, y.Name)); return l; }
  static bool Ours(Type t) { return t.Assembly == Mod && t.IsClass; }

  // ----- Ecriture -----
  public static byte[] Write() {
    var s = new MemoryStream(); var w = new BinaryWriter(s); var roots = Roots(); w.Write(roots.Count);
    foreach (var f in roots) { w.Write(f.DeclaringType.Name + "." + f.Name); Write(w, f.GetValue(null), f.FieldType); }
    w.Flush(); return s.ToArray();
  }
  static void Write(BinaryWriter w, object o, Type t) {
    if (o == null) { w.Write((byte)'0'); return; }
    if (t == typeof(string)) { w.Write((byte)'s'); w.Write((string)o); }
    else if (t == typeof(int) || t.IsEnum) { w.Write((byte)'i'); w.Write(Convert.ToInt32(o)); }
    else if (t == typeof(float)) { w.Write((byte)'f'); w.Write((float)o); }
    else if (t == typeof(bool)) { w.Write((byte)'b'); w.Write((bool)o); }
    else if (t == typeof(ulong)) { w.Write((byte)'u'); w.Write((ulong)o); }
    else if (o is IDictionary) { var d = (IDictionary)o; var g = t.GetGenericArguments(); w.Write((byte)'d'); w.Write(d.Count); foreach (DictionaryEntry e in d) { Write(w, e.Key, g[0]); Write(w, e.Value, g[1]); } }
    else if (o is IList) { var l = (IList)o; w.Write((byte)'l'); w.Write(l.Count); foreach (var x in l) Write(w, x, t.GetGenericArguments()[0]); }
    else if (Ours(t)) { var fs = Fields(t); w.Write((byte)'o'); w.Write(fs.Count); foreach (var f in fs) { w.Write(f.Name); Write(w, f.GetValue(o), f.FieldType); } }
    else if (t.Name == "ObjectGuid") { w.Write((byte)'g'); w.Write((ulong)Fields(t)[0].GetValue(o)); }
    else throw new Exception("type inconnu du banc dans une sauvegarde : " + t);
  }

  // ----- Lecture : ce qui manque reste vide, comme dans une ancienne sauvegarde. Aucun constructeur n'est appele. -----
  public static void Read(byte[] data) {
    Lost.Clear(); var r = new BinaryReader(new MemoryStream(data)); var roots = new Dictionary<string, FieldInfo>(); foreach (var f in Roots()) roots[f.DeclaringType.Name + "." + f.Name] = f;
    for (int n = r.ReadInt32(); n > 0; n--) { string name = r.ReadString(); FieldInfo f; roots.TryGetValue(name, out f); object v = Read(r, f == null ? null : f.FieldType, name); if (f == null) Lose(name + " n'existe plus"); else if (v != null) f.SetValue(null, v); }
  }
  static void Lose(string what) { if (!Lost.Contains(what)) Lost.Add(what); }
  static object Read(BinaryReader r, Type t, string at) {
    char c = (char)r.ReadByte(); object v; Type made;
    switch (c) {
      case '0': return null;
      case 's': v = r.ReadString(); made = typeof(string); break;
      case 'i': { int i = r.ReadInt32(); if (t != null && t.IsEnum) return Enum.ToObject(t, i); v = i; made = typeof(int); break; }
      case 'f': v = r.ReadSingle(); made = typeof(float); break;
      case 'b': v = r.ReadBoolean(); made = typeof(bool); break;
      case 'u': v = r.ReadUInt64(); made = typeof(ulong); break;
      case 'g': { ulong id = r.ReadUInt64(); if (t == null || t.Name != "ObjectGuid") { v = id; made = typeof(void); break; } v = FormatterServices.GetUninitializedObject(t); Fields(t)[0].SetValue(v, id); return v; }
      case 'd': { bool ok = t != null && typeof(IDictionary).IsAssignableFrom(t); var g = ok ? t.GetGenericArguments() : new Type[2]; var d = ok ? (IDictionary)Activator.CreateInstance(t) : null;
        for (int n = r.ReadInt32(); n > 0; n--) { object k = Read(r, g[0], at + "[cle]"), x = Read(r, g[1], at + "[]"); if (ok && k != null) d[k] = x; } if (!ok && t != null) Lose(at + " a change de type"); return d; }
      case 'l': { bool ok = t != null && t.IsGenericType && typeof(IList).IsAssignableFrom(t); var l = ok ? (IList)Activator.CreateInstance(t) : null;
        for (int n = r.ReadInt32(); n > 0; n--) { object x = Read(r, ok ? t.GetGenericArguments()[0] : null, at + "[]"); if (ok) l.Add(x); } if (!ok && t != null) Lose(at + " a change de type"); return l; }
      case 'o': { bool ok = t != null && Ours(t); object o = ok ? FormatterServices.GetUninitializedObject(t) : null;
        for (int n = r.ReadInt32(); n > 0; n--) { string name = r.ReadString(); var f = ok ? t.GetField(name, A) : null; string where = (ok ? t.Name : at) + "." + name; object x = Read(r, f == null ? null : f.FieldType, where); if (ok && f == null) Lose(where + " n'existe plus"); else if (ok && x != null) f.SetValue(o, x); }
        if (!ok && t != null) Lose(at + " a change de type"); return o; }
      default: throw new Exception("sauvegarde du banc illisible a " + at);
    }
    if (t == null) return null;
    if (t != made) { Lose(at + " a change de type"); return null; }
    return v;
  }

  // ----- Remplissage -----
  static int sHour;
  public static object Fill(Type t) {
    if (t == typeof(string)) return "x";
    if (t == typeof(int)) return 1;
    if (t == typeof(float)) return 5f + sHour++ * 0.125f;
    if (t == typeof(bool)) return true;
    if (t == typeof(ulong)) return 42UL;
    if (t.IsEnum) return Enum.ToObject(t, 1);
    if (typeof(IDictionary).IsAssignableFrom(t)) { var d = (IDictionary)Activator.CreateInstance(t); var g = t.GetGenericArguments(); d[Fill(g[0])] = Fill(g[1]); return d; }
    if (typeof(IList).IsAssignableFrom(t)) { var l = (IList)Activator.CreateInstance(t); for (int i = 0; i < 2; i++) l.Add(Fill(t.GetGenericArguments()[0])); return l; }
    object o = FormatterServices.GetUninitializedObject(t);
    foreach (var f in Fields(t)) f.SetValue(o, Fill(f.FieldType));
    return o;
  }
  public static void FillAll() { foreach (var f in Roots()) f.SetValue(null, Fill(f.FieldType)); }
  public static List<string> EnumValues() {
    var l = new List<string>();
    foreach (var name in Enums) { var t = Mod.GetType("EmotionsTS3." + name); if (t != null) foreach (var v in Enum.GetValues(t)) l.Add(name + "." + v + "=" + Convert.ToInt32(v)); }
    return l;
  }
}
static class SaveWriter { static int Main(string[] a) { Save.FillAll(); File.WriteAllBytes(a[0], Save.Write()); File.WriteAllLines(a[0] + ".enums", Save.EnumValues().ToArray()); return 0; } }
