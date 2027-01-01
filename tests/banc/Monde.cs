// Un monde minimal pour Extremes.cs et Anciennes.cs : Sims, terrains, familles et relations, sans le jeu.
// Independant de Bench.cs : comparer.py le compile aussi avec le code de main.
using System; using System.Collections.Generic; using System.Reflection; using System.Runtime.Remoting.Messaging; using System.Runtime.Remoting.Proxies; using System.Runtime.Serialization;
using Sims3.Gameplay.Actors; using Sims3.Gameplay.ActorSystems; using Sims3.Gameplay.CAS; using Sims3.Gameplay.Core; using Sims3.Gameplay.Skills; using Sims3.Gameplay.Socializing; using Sims3.Gameplay.Utilities; using Sims3.SimIFace; using Sims3.SimIFace.CAS; using EmotionsTS3;
// Remplace les services du moteur (interfaces de ScriptCore) : reponses vides, comme Fake dans Bench.cs.
class Moteur : RealProxy {
  static Random sRandom = new Random(7);
  public static void Reset() { sRandom = new Random(7); } // le meme hasard a chaque lancement
  public Moteur(Type t) : base(t) { }
  public override IMessage Invoke(IMessage m) {
    var c = (IMethodCallMessage)m; var mi = (MethodInfo)c.MethodBase; Type t = mi.ReturnType; object r = null; var ps = mi.GetParameters(); var o = new object[ps.Length];
    for (int i = 0; i < ps.Length; i++) { var e = ps[i].ParameterType; if (!e.IsByRef) { o[i] = c.Args[i]; continue; } e = e.GetElementType(); o[i] = e == typeof(string) ? "texte" : e.IsValueType ? Activator.CreateInstance(e) : null; }
    if (mi.Name == "IsInstalled" || mi.Name == "GetLocalizedString" && t == typeof(bool)) r = true; else if (mi.Name == "NextDouble") r = sRandom.NextDouble(); else if (mi.Name == "HashString64") r = (ulong)c.Args[0].ToString().GetHashCode();
    else if (t == typeof(string)) r = c.ArgCount > 0 && c.Args[0] != null ? c.Args[0].ToString() : ""; else if (t != typeof(void) && t.IsValueType) r = Activator.CreateInstance(t); else if (t.IsInterface) r = new Moteur(t).GetTransparentProxy(); else if (mi.Name == "GetType") r = typeof(object);
    return new ReturnMessage(r, o, o.Length, c.LogicalCallContext, c);
  }
}
public static class Monde {
  const BindingFlags A = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
  public static int Failed;
  public static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) Failed++; }
  public static T Raw<T>() { object o = FormatterServices.GetUninitializedObject(typeof(T)); GC.SuppressFinalize(o); return (T)o; }
  public static void Set(object o, string f, object v) { for (Type t = o.GetType(); t != null; t = t.BaseType) { var x = t.GetField(f, A); if (x != null) { x.SetValue(o, v); return; } } throw new Exception("champ " + f + " sur " + o.GetType()); }

  public static readonly List<Sim> Sims = new List<Sim>();
  static Household sHome;
  static ulong sId;

  public static void Open() {
    foreach (var t in typeof(World).Assembly.GetTypes()) if (!t.IsGenericType && !t.IsInterface) foreach (var f in t.GetFields(A))
      if (f.IsStatic && !f.IsLiteral && f.FieldType.IsInterface && f.FieldType.Assembly == t.Assembly) try { if (f.GetValue(null) == null) f.SetValue(null, new Moteur(f.FieldType).GetTransparentProxy()); } catch (Exception) { } // Animation : sans effet ici
    typeof(GameUtils).GetField("sProductFlags", A).SetValue(null, (ProductVersion)0xFFFFFFFF);
    EmotionText.Source = k => k + " %1 %2"; EmotionsTS3.Main.kNotifications = false; EmotionBuff.Register(); New();
  }

  // Un monde vide, pour que chaque cas parte du meme point.
  public static void New() {
    Moteur.Reset(); Store.Clear(); Store.sDisabled = false; Intimacy.Reset(); Tastes.Reset(); Keepsakes.Reset(); Rumors.Reset(); Sims.Clear(); Relationship.sAllRelationships.Clear(); Household.sHouseholdList.Clear();
    sHome = Raw<Household>(); var m = Raw<Household.Members>(); foreach (var f in typeof(Household.Members).GetFields(A)) if (!f.IsStatic && f.FieldType == typeof(List<SimDescription>)) f.SetValue(m, new List<SimDescription>()); Set(sHome, "mMembers", m); Household.sHouseholdList.Add(sHome);
    sId = 1000; Hour(100f);
  }

  static void Hour(float h) { typeof(SimClock).GetField("sSimTickCnt", A).SetValue(null, SimClock.ConvertToTicks(h, TimeUnit.Hours)); }
  public static void Wait(float h) { var f = typeof(SimClock).GetField("sSimTickCnt", A); f.SetValue(null, (long)f.GetValue(null) + SimClock.ConvertToTicks(h, TimeUnit.Hours)); }

  public static Lot NewLot(ulong id) { var lot = Raw<Lot>(); Set(lot, "mLotId", id); Set(lot, "mSims", new List<Sim>()); Set(lot, "mAnimals", new List<Sim>()); Set(lot, "mLotType", LotType.Residential); return lot; }

  public static Sim NewSim(Lot lot, CASAgeGenderFlags age) {
    ulong id = sId++; var a = Raw<Sim>(); var d = Raw<SimDescription>();
    Set(a, "mSimDescription", d); Set(d, "mSim", a); Set(d, "mSimDescriptionId", id); Set(d, "mFirstName", "Sim" + id); Set(d, "mTraitManager", new TraitManager());
    Set(d, "mSimFlags", age | CASAgeGenderFlags.Human | (id % 2 == 0 ? CASAgeGenderFlags.Male : CASAgeGenderFlags.Female)); Set(d, "mIsValidDescription", true);
    Set(a, "mBuffManager", new BuffManager(a)); Set(a, "mMoodManager", new MoodManager(a)); Set(d, "mGenealogy", new Genealogy(d)); Set(d, "OccultManager", new OccultManager(d));
    d.SkillManager = Raw<SkillManager>(); Set(d.SkillManager, "mSimDescription", d); Set(d.SkillManager, "mSkillModifiers", new Dictionary<SkillNames, float>()); Set(d.SkillManager, "mValues", new Dictionary<ulong, Skill>());
    if (lot != null) { Set(a, "mLotCurrent", lot); lot.mSims.Add(a); }
    sHome.AllSimDescriptions.Add(d); Sims.Add(a); return a;
  }

  public static void Know(Sim a, Sim b, float liking) {
    var x = a.SimDescription; var y = b.SimDescription; var r = Raw<Relationship>(); r.SimDescriptionA = x; r.SimDescriptionB = y; var l = Raw<LongTermRelationship>(); Set(l, "mLiking", liking); Set(l, "mParent", r); Set(r, "mLTR", l); Put(x, y, r); Put(y, x, r);
  }
  static void Put(SimDescription x, SimDescription y, Relationship r) { Dictionary<SimDescription, Relationship> d; if (!Relationship.sAllRelationships.TryGetValue(x, out d)) Relationship.sAllRelationships[x] = d = new Dictionary<SimDescription, Relationship>(); d[y] = r; }

  public static void Parent(Sim parent, Sim child) { var p = parent.SimDescription.Genealogy; var c = child.SimDescription.Genealogy; p.mChildren.Add(c); c.mNaturalParents.Add(p); }

  public static BuffNames Moodlet(int i, int value, MoodAxis axis) {
    var n = (BuffNames)(0xBA0000UL + (ulong)i); var all = BuffManager.BuffDictionary; if (all.ContainsKey((ulong)n)) return n;
    var d = new Buff.BuffData(); d.mBuffGuid = n; d.mBuffName = "Moodlet" + i; d.mDescription = ""; d.mEffectValue = value; d.mAxisEffected = axis; d.mTimeoutSimMinutes = -1; d.mProductVersion = ProductVersion.BaseGame; d.mAvailabilityFlags = (CASAGSAvailabilityFlags)127;
    d.mIncreasedEffectivenessList = new List<SocialManager.SocialEffectiveness>(); d.mReducedEffectivenessList = d.mIncreasedEffectivenessList; all[(ulong)n] = new Buff(d).CreateBuffInstance(); return n;
  }
}
