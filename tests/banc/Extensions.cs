// Exemple_Souvenir.xml et Exemple_Animation.xml doivent etre dans le dossier, reecrits par tools/make_addon.py (modele vide).
// Lit les classements d'autres mods avec le vrai lecteur XML du jeu. Se compile comme Bench.cs, dans le meme dossier, avec -main:ExtensionBench.
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Runtime.Remoting.Messaging; using System.Runtime.Remoting.Proxies;
using Sims3.SimIFace; using Sims3.Gameplay.Utilities; using EmotionsTS3;
class FakeResources : RealProxy {
  public static readonly Dictionary<ResourceKey, string> Files = new Dictionary<ResourceKey, string>();
  static List<ResourceKey> sKeys; static int sAt; public static string Locale = "fr-fr";
  public FakeResources(Type t) : base(t) { }
  public override IMessage Invoke(IMessage m) {
    var c = (IMethodCallMessage)m; var mi = (MethodInfo)c.MethodBase; object r = null; string xml;
    if (mi.Name == "CreateKeySearch") { sKeys = new List<ResourceKey>(Files.Keys); sAt = -1; r = 1u; }
    else if (mi.Name == "KeySearchMoveNext") r = ++sAt < sKeys.Count;
    else if (mi.Name == "KeySearchGetCurrent") r = sKeys[sAt];
    else if (mi.Name == "ReadXml") r = Files.TryGetValue((ResourceKey)c.Args[0], out xml) ? new System.Xml.XmlTextReader(new StringReader(xml)) : null;
    else if (mi.Name == "GetLocale") r = Locale;
    else if (mi.Name == "GetType") r = typeof(object);
    else if (mi.ReturnType != typeof(void) && mi.ReturnType.IsValueType) r = Activator.CreateInstance(mi.ReturnType);
    return new ReturnMessage(r, null, 0, c.LogicalCallContext, c);
  }
}
static class ExtensionBench {
  const BindingFlags A = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
  const ulong Custom = 0x1234567890ABCDEF;
  static int fail; static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static EmotionTable Load(string extension) {
    var key = new ResourceKey(7, EmotionMap.kXmlType, EmotionMap.kExtensionGroup);
    if (extension == null) FakeResources.Files.Remove(key); else FakeResources.Files[key] = extension;
    var t = new EmotionTable();
    typeof(EmotionMap).GetMethod("Read", A).Invoke(null, new object[] { t, XmlDbData.ReadData(new ResourceKey(1, EmotionMap.kXmlType, 0), false) });
    typeof(EmotionMap).GetMethod("ReadExtensions", A).Invoke(null, new object[] { t });
    return t;
  }
  const string Blank = "<Entry><Moodlet></Moodlet><Emotion></Emotion><Weight></Weight><Comfort></Comfort></Entry>";
  static string Map(string rows) { return "<EmotionsTS3_Map>" + Blank + rows + "</EmotionsTS3_Map>"; }
  static int Main() {
    AppDomain.CurrentDomain.SetData("CASUtils", new FakeResources(typeof(Sims3.SimIFace.CAS.ICASUtils)).GetTransparentProxy());
    foreach (var t in typeof(World).Assembly.GetTypes()) if (!t.IsGenericType && !t.IsInterface) foreach (var f in t.GetFields(A))
      if (!f.IsLiteral && f.FieldType.IsInterface && f.FieldType.Assembly == t.Assembly) try { f.SetValue(null, new FakeResources(f.FieldType).GetTransparentProxy()); } catch (Exception) { }
    FakeResources.Files[new ResourceKey(1, EmotionMap.kXmlType, 0)] = File.ReadAllText("../EmotionsTS3/xml/EmotionsTS3_Map.xml");
    var r = Load(null); Ok(r.Entries.Count == 274 && r.Extensions == 0 && r.Problems.Count == 0, "classement du mod seul : " + r.Entries.Count);
    r = Load(File.ReadAllText("../EmotionsTS3/docs/exemple/Exemple_Moodlets.xml"));
    Ok(r.Entries.Count == 275 && r.Extensions == 1 && r.ExtensionEntries == 2 && r.Problems.Count == 0, "avec l'exemple : " + r.Entries.Count);
    Ok(r.Entries.ContainsKey(Custom) && r.Entries[Custom].Emotion == Emotion.Inspired && r.Entries[Custom].Weight == 3f, "moodlet d'un autre mod");
    r = Load(Map("<Entry><Moodlet>Truc=0x1234567890ABCDEF</Moodlet><Emotion>Sad</Emotion></Entry><Entry><Moodlet>Amused</Moodlet><Emotion>Triste</Emotion></Entry><Entry><Moodlet>Nimporte</Moodlet><Emotion>Sad</Emotion></Entry>"));
    Ok(r.Entries[Custom].Emotion == Emotion.Sad && r.Entries[Custom].Weight == 0f && r.Problems.Count == 2, "colonnes absentes, et lignes refusees signalees : " + string.Join(" ; ", r.Problems.ToArray()));
    r = Load("<casse"); Ok(r.Entries.Count == 274 && r.Problems.Count == 1, "un fichier casse ne bloque pas le reste");
    r = Load(Map("<Entry><Moodlet>Amused</Moodlet><Weight/></Entry>")); Ok(r.Entries.Count == 274 && r.Problems.Count == 1, "balise <Weight/> : refusee par le jeu, et signalee");
    r = Load(Map("<Entry><!-- a --><Moodlet>0x1234567890ABCDEF</Moodlet><!-- b --><Emotion>Sad</Emotion></Entry>")); Ok(r.Entries.ContainsKey(Custom) && r.Problems.Count == 0, "commentaires dans une <Entry>");
    r = Load("<EmotionsTS3_Map><Entry><Moodlet>0x1234567890ABCDEF</Moodlet><Emotion>Sad</Emotion></Entry></EmotionsTS3_Map>"); Ok(!r.Entries.ContainsKey(Custom), "sans modele vide, le jeu avale la premiere ligne : a garder dans le guide");
    const string Row = "<CustomEmotion><Key>{0}</Key><Like>{1}</Like><Color>{2}</Color><Name>{3}</Name><Name_fr>{4}</Name_fr><Effect></Effect><Art></Art><SkillsUp>{5}</SkillsUp><SkillsDown></SkillsDown><Icon></Icon></CustomEmotion>";
    string none = string.Format(Row, "", "", "", "", "", ""), good = string.Format(Row, "Banc_Nostalgique", "Sad", "C08A5B", "Nostalgic|Very|Lost", "Nostalgique|Tres|Perdu|Nostalgique|Tres|Perdue", "Writing, Painting");
    const string Use = "<Entry><Moodlet>Amused</Moodlet><Emotion>Banc_Nostalgique</Emotion></Entry>";
    r = Load(Map(Use).Replace("<EmotionsTS3_Map>", "<EmotionsTS3_Map>" + none + good)); Emotion added; bool there = Emotions.TryFind("banc_nostalgique", out added); var c = Emotions.Find(added);
    Ok(there && r.Problems.Count == 0 && c.Like == Emotion.Sad && c.Color == 0xFFC08A5B && c.Names[0] == (FakeResources.Locale == "fr-fr" ? "Nostalgique" : "Nostalgic") && c.Names[5] == "Perdue" && c.Effect == null && c.SkillsUp.Length == 2 && c.SkillsDown.Length == 0, "emotion ajoutee : lue, en francais");
    FakeResources.Locale = "de-de"; Emotions.Clear(); Load(Map(Use).Replace("<EmotionsTS3_Map>", "<EmotionsTS3_Map>" + none + good)); Ok(Emotions.Find(added).Names[0] == "Nostalgic", "langue absente : texte par defaut");
    foreach (var pair in r.Entries) if (pair.Value.Emotion == added) there = false; Ok(!there && r.ExtensionEntries == 1, "moodlet du jeu classe dans l'emotion ajoutee");
    Emotions.Clear(); FakeResources.Files[new ResourceKey(9, EmotionMap.kXmlType, EmotionMap.kExtensionGroup)] = "<m>" + none + good + "</m>";
    r = Load(Map(Use)); Ok(r.Problems.Count == 0 && r.Extensions == 2 && r.ExtensionEntries == 1, "un mod peut utiliser l'emotion d'un autre, quel que soit l'ordre : " + string.Join(" ; ", r.Problems.ToArray()));
    FakeResources.Files.Remove(new ResourceKey(9, EmotionMap.kXmlType, EmotionMap.kExtensionGroup)); Emotions.Clear();
    r = Load(Map(Use)); Ok(r.Problems.Count == 1 && r.Entries.Count == 274, "emotion inconnue : ligne refusee et signalee");
    r = Load("<m>" + none + string.Format(Row, "Banc_Faux", "Triste", "zz", "a|b", "", "Peindre") + "</m>"); Ok(Emotions.CustomCount == 0 && r.Problems.Count == 3, "description fausse : refusee et expliquee : " + string.Join(" ; ", r.Problems.ToArray()));
    CustomMemories.Clear(); FakeResources.Locale = "fr-fr"; r = Load(File.ReadAllText("Exemple_Souvenir.xml")); var song = CustomMemories.Find("exemple_musique"); var bet = CustomMemories.Find("Exemple_Pari");
    Ok(r.Problems.Count == 0 && r.Extensions == 1 && CustomMemories.Count == 2 && song.Title == "La chanson qui a tout changé" && song.Strength == 6f && song.Days == 3f && song.Emotion == Emotion.Inspired && song.TalkWith == null && bet.Nature == MemoryNature.Grudge && bet.Days == 1f && bet.TalkWith == "Réclamer une revanche", "souvenirs ajoutes : lus depuis l'exemple, en francais : " + string.Join(" ; ", r.Problems.ToArray()));
    const string Memo = "<CustomMemory><Key>{0}</Key><Emotion>{1}</Emotion><Nature>{2}</Nature><Moodlet>{3}</Moodlet><Title>{4}</Title></CustomMemory>"; string blank = string.Format(Memo, "", "", "", "", "");
    CustomMemories.Clear(); r = Load("<m>" + blank + string.Format(Memo, "SansTiret", "Sad", "", "", "T") + string.Format(Memo, "B_1", "Triste", "", "", "T") + string.Format(Memo, "B_2", "Fine", "", "", "T") + string.Format(Memo, "B_3", "Sad", "Mean", "", "T") + string.Format(Memo, "B_4", "Sad", "", "", "") + string.Format(Memo, "B_5", "Sad", "", "Nimporte, Amused", "T") + string.Format(Memo, "b_5", "Sad", "", "", "T") + "</m>");
    Ok(CustomMemories.Count == 1 && r.Problems.Count == 7, "souvenirs mal decrits : refuses et expliques : " + string.Join(" ; ", r.Problems.ToArray()));
    CustomMemories.Clear(); FakeResources.Files[new ResourceKey(9, EmotionMap.kXmlType, EmotionMap.kExtensionGroup)] = "<m>" + none + good + "</m>"; r = Load("<m>" + blank + string.Format(Memo, "B_6", "Banc_Nostalgique", "", "", "T") + "</m>");
    Ok(r.Problems.Count == 0 && CustomMemories.Find("B_6") != null && CustomMemories.Find("B_6").Emotion == added, "un souvenir peut porter l'emotion d'un autre mod"); FakeResources.Files.Remove(new ResourceKey(9, EmotionMap.kXmlType, EmotionMap.kExtensionGroup)); Emotions.Clear(); CustomMemories.Clear();
    Func<Emotion, bool, bool, string> plays = (e, child, female) => string.Join(" ", Clips.For(e, child, female).ToArray());
    EmotionsTS3.Main.kMapReport = true; Clips.Exists = n => !n.StartsWith("a_EmotionsTS3_") || n.StartsWith("a_EmotionsTS3_Happy_1") || n.StartsWith("a_EmotionsTS3_Sad_1");
    CustomAnimations.Clear(); r = Load(File.ReadAllText("Exemple_Animation.xml"));
    Ok(r.Problems.Count == 0 && r.Extensions == 1 && CustomAnimations.Count == 2, "animations ajoutees : lues depuis l'exemple : " + string.Join(" ; ", r.Problems.ToArray()));
    Ok(plays(Emotion.Happy, false, true) == "a_EmotionsTS3_Happy_1_x a_trait_lovesOutdoors_x" && plays(Emotion.Relieved, false, false) == "a_trait_lovesOutdoors_x" && plays(Emotion.Happy, true, true) == "" && plays(Emotion.Proud, true, false) == "c_trait_virtuoso_x" && plays(Emotion.Proud, false, false) == "", "animations ajoutees : en plus de celles des Sims 4, et chaque age a les siennes");
    const string Anim = "<CustomAnimation><Clip>{0}</Clip><Emotion>{1}</Emotion><Gender>{2}</Gender></CustomAnimation>"; string noAnim = string.Format(Anim, "", "", "");
    CustomAnimations.Clear(); r = Load("<m>" + none + good + noAnim + string.Format(Anim, "a_B_Elle_x", "Banc_Nostalgique", "Female") + string.Format(Anim, "a_B_Lui_x", "Angry", "Male") + "</m>"); Emotions.TryFind("Banc_Nostalgique", out added);
    Ok(r.Problems.Count == 0 && plays(added, false, true) == "a_B_Elle_x" && plays(added, false, false) == "a_EmotionsTS3_Sad_1_x" && plays(Emotion.Sad, false, true) == "a_EmotionsTS3_Sad_1_x" && plays(Emotion.Angry, false, true) == "" && plays(Emotion.Angry, false, false) == "a_B_Lui_x", "animations ajoutees : genre, et emotion d'un mod (sinon celles du modele)");
    CustomAnimations.Clear(); Emotions.Clear(); Clips.Exists = n => n != "a_B_Absente_x";
    r = Load("<m>" + noAnim + string.Format(Anim, "b_B_x", "Sad", "") + string.Format(Anim, "a_B_y", "Sad", "") + string.Format(Anim, "a_B_é_x", "Sad", "") + string.Format(Anim, "a_B1_x", "Triste", "") + string.Format(Anim, "a_B2_x", "Sad", "Fille") + string.Format(Anim, "c_B3_x", "Flirty, Sad", "") + string.Format(Anim, "C_b3_x", "Sad", "") + string.Format(Anim, "c_b3_X", "Sad", "") + string.Format(Anim, "a_B_Absente_x", "Curious, Fine", "") + "</m>");
    Ok(CustomAnimations.Count == 2 && r.Problems.Count == 11 && plays(Emotion.Flirty, true, true) == "" && plays(Emotion.Curious, false, true).IndexOf("Absente") < 0, "animations mal decrites : refusees et expliquees, clip absent ignore : " + string.Join(" ; ", r.Problems.ToArray()));
    CustomAnimations.Clear(); EmotionsTS3.Main.kMapReport = false; Clips.Exists = n => false;
    r = Load(null);
    EmotionText.Source = k => k == "MapReport" ? "%1|%2|%3|%5|%6|%7|%4" : k;
    typeof(EmotionMap).GetMethod("Report", A).Invoke(null, new object[] { r });
    var waiting = (List<string>)typeof(EmotionsTS3.Main).GetField("sWaiting", A).GetValue(null);
    Ok(waiting.Count == 1 && waiting[0] == "274|0|0|0|0|0|", "rapport garde tant que le panneau des notifications n'existe pas : " + string.Join(" ; ", waiting.ToArray()));
    return fail;
  }
}
