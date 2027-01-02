// Exemple_Souvenir.xml, Exemple_Animation.xml Exemple_Reglages.xml et Exemple_Attirances.xml doivent etre dans le dossier, reecrits par tools/make_addon.py (modele vide).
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
  static string Problems(EmotionTable r) { return string.Join(" ; ", r.Problems.ToArray()); }
  // Recharge comme le jeu : les listes sont videes d'abord.
  static EmotionTable Fresh(string extension) { Emotions.Clear(); CustomMemories.Clear(); CustomAnimations.Clear(); CustomSettings.Clear(); CustomTastes.Clear(); return Load(extension); }
  static Emotion Of(Sims3.Gameplay.ActorSystems.BuffNames b) { var map = (Dictionary<ulong, MapEntry>)typeof(EmotionMap).GetField("sMap", A).GetValue(null); return map[(ulong)b].Emotion; }
  static float WeightOf(Sims3.Gameplay.ActorSystems.BuffNames b) { var map = (Dictionary<ulong, MapEntry>)typeof(EmotionMap).GetField("sMap", A).GetValue(null); return map[(ulong)b].Weight; }
  static void Settings() {
    const Sims3.Gameplay.ActorSystems.BuffNames Music = Sims3.Gameplay.ActorSystems.BuffNames.EnjoyingMusic, Memory = Sims3.Gameplay.ActorSystems.BuffNames.GoodMemories;
    // La ressource du mod, telle que EmotionMap.Load la demande par son nom.
    FakeResources.Files[new ResourceKey(ResourceUtils.HashString64("EmotionsTS3_Map"), EmotionMap.kXmlType, 0)] = FakeResources.Files[new ResourceKey(1, EmotionMap.kXmlType, 0)];
    var file = new ResourceKey(7, EmotionMap.kXmlType, EmotionMap.kExtensionGroup); string example = File.ReadAllText("Exemple_Reglages.xml"), locale = FakeResources.Locale; FakeResources.Locale = "fr-fr";
    Store.sSettings = null; var r = Fresh(example); var on = CustomSettings.Find("exemple_musique_ON"); var strength = CustomSettings.Find("Exemple_Musique_Strength"); var days = CustomSettings.Find("Exemple_Musique_Days");
    Ok(r.Problems.Count == 0 && CustomSettings.Count == 3 && on.ModName == "Exemple : musique et émotions" && on.Mod == "Example: Music and Emotions" && CustomSettings.Mods().Count == 1 && strength.ChoiceNames[2] == "Forte" && strength.Choices[2] == "Strong" && days.Step == 0.5f, "reglages : lus depuis l'exemple, en francais : " + Problems(r));
    Ok(SettingApi.IsOn("Exemple_Musique_On") && SettingApi.Get("Exemple_Musique_Strength") == "Normal" && SettingApi.Number("Exemple_Musique_Days") == 3f && SettingApi.Get("Inconnu_A") == null && !SettingApi.IsOn("Inconnu_A") && SettingApi.Number("Exemple_Musique_Strength") == 0f, "reglages : valeurs d'origine");
    EmotionMap.Load(false); float usual = WeightOf(Memory); Emotion was; { Store.sSettings = new Dictionary<string, string>(); Store.sSettings["exemple_musique_on"] = "false"; EmotionMap.Load(false); was = Of(Music); Store.sSettings = null; EmotionMap.Load(false); }
    Ok(Of(Music) == Emotion.Nostalgic && was != Emotion.Nostalgic, "reglages : une ligne <If> suit la valeur de la sauvegarde");
    var heard = new List<string>(); SettingApi.Listen(delegate(object[] x) { heard.Add(x[0] + "=" + x[1]); }); SettingApi.Listen(delegate(object[] x) { throw new Exception("panne voulue d'un autre mod"); });
    Ok(SettingApi.Set("exemple_musique_strength", "strong") && WeightOf(Memory) == 6f && SettingApi.Set("Exemple_Musique_Strength", "Weak") && WeightOf(Memory) == 1f && SettingApi.Set("Exemple_Musique_Strength", "Normal") && WeightOf(Memory) == usual && string.Join(" ", heard.ToArray()) == "Exemple_Musique_Strength=Strong Exemple_Musique_Strength=Weak Exemple_Musique_Strength=Normal", "reglages : un changement s'applique tout de suite, et previent les mods malgre la panne de l'un d'eux");
    Ok(Store.sSettings.Count == 0, "reglages : la sauvegarde ne garde que ce qui differe de l'origine"); heard.Clear();
    Ok(!SettingApi.Set("Exemple_Musique_Days", "15") && !SettingApi.Set("Exemple_Musique_Days", "beaucoup") && !SettingApi.Set("Exemple_Musique_Days", "NaN") && !SettingApi.Set("Exemple_Musique_Days", null) && !SettingApi.Set("Exemple_Musique_Strength", "Enorme") && !SettingApi.Set("Inconnu_A", "true") && SettingApi.Set("Exemple_Musique_Days", "3.0") && heard.Count == 0, "reglages : valeurs impossibles refusees, et rien a dire si rien ne change");
    Ok(days.Move("3", 1) == "3.5" && days.Move("14", 1) == "14" && days.Move("1", -1) == "1" && days.Move("x", 0) == "1", "reglages : les boutons restent dans les bornes");
    var culture = System.Threading.Thread.CurrentThread.CurrentCulture; System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR"); SettingApi.Set("Exemple_Musique_Days", "4.5"); Ok(SettingApi.Get("Exemple_Musique_Days") == "4.5" && SettingApi.Number("Exemple_Musique_Days") == 4.5f, "reglages : toujours un point, meme sur un ordinateur en francais"); System.Threading.Thread.CurrentThread.CurrentCulture = culture;
    Fresh(example.Replace("<Max>14</Max>", "<Max>4</Max>")); Ok(SettingApi.Number("Exemple_Musique_Days") == 3f, "reglages : une valeur que le mod ne permet plus redevient celle d'origine");
    Fresh(null); Ok(SettingApi.Get("Exemple_Musique_Days") == null && Store.sSettings.Count == 1, "reglages : mod retire, rien ne casse"); Fresh(example); Ok(SettingApi.Number("Exemple_Musique_Days") == 4.5f, "reglages : mod remis, son choix revient");
    heard.Clear(); var changed = CustomSettings.Changed(); Store.Clear(); CustomSettings.Announce(changed); Ok(changed.Count == 1 && string.Join(" ", heard.ToArray()) == "Exemple_Musique_Days=3", "reglages : desinstallation, retour a l'origine et mods prevenus");
    // Deux mods qui se repondent sans fin.
    int turns = 0; SettingApi.Listen(delegate(object[] x) { if ((string)x[0] == "Exemple_Musique_On") { turns++; SettingApi.Set("Exemple_Musique_On", (string)x[1] == "true" ? "false" : "true"); } }); SettingApi.Set("Exemple_Musique_On", "false"); Ok(turns > 0 && turns < 20, "reglages : deux mods qui se repondent ne bloquent pas le jeu (" + turns + ")");
    ((System.Collections.IList)typeof(SettingApi).GetField("sListeners", A).GetValue(null)).Clear(); Store.sSettings = null;
    CustomSettings.Clear(); typeof(CustomSettings).GetField("sRead", A).SetValue(null, false); Ok(SettingApi.Number("Exemple_Musique_Days") == 3f, "reglages : un autre mod peut demander une valeur avant le chargement du monde");
    Func<string, string, string, string, string, string, string, string> row = (key, mod, type, normal, choices, min, max) => "<CustomSetting><Key>" + key + "</Key><Mod>" + mod + "</Mod><Name>" + (key == "" ? "" : "N") + "</Name><Type>" + type + "</Type><Default>" + normal + "</Default><Choices>" + choices + "</Choices><Min>" + min + "</Min><Max>" + max + "</Max><Step></Step></CustomSetting>";
    string blank = row("", "", "", "", "", "", "");
    r = Fresh("<m>" + blank + row("SansTiret", "M", "", "", "", "", "") + row("B_1", "", "", "", "", "", "") + row("B_2", "M", "Texte", "", "", "", "") + row("B_3", "M", "Choice", "", "Un", "", "") + row("B_4", "M", "Choice", "", "Un|un", "", "") + row("B_5", "M", "Choice", "Trois", "Un|Deux", "", "") + row("B_6", "M", "Number", "", "", "5", "1") + row("B_7", "M", "Number", "9", "", "1", "5") + row("B_8", "M", "", "peut-etre", "", "", "") + row("B_9", "M", "", "", "", "", "") + row("b_9", "M", "", "", "", "", "") + "</m>");
    Ok(CustomSettings.Count == 1 && r.Problems.Count == 10 && SettingApi.Get("B_9") == "false", "reglages mal decrits : refuses et expliques : " + Problems(r));
    string condition = "<Entry><Moodlet></Moodlet><Emotion></Emotion><If></If></Entry><Entry><Moodlet>Amused</Moodlet><Emotion>Sad</Emotion><If>{0}</If></Entry>";
    int refused = 0; foreach (string wrong in new[] { "Inconnu_A", "B_9=oui", "B_3=Un" }) { r = Fresh("<m>" + blank + row("B_9", "M", "", "true", "", "", "") + string.Format(condition, wrong) + "</m>"); if (r.Problems.Count == 1 && r.ExtensionEntries == 0) refused++; } Ok(refused == 3, "condition <If> impossible : ligne ignoree et signalee");
    r = Fresh("<m>" + blank + row("B_9", "M", "", "", "", "", "") + string.Format(condition, "B_9 = false") + "</m>"); Ok(r.Problems.Count == 0 && r.ExtensionEntries == 1, "condition <If> : Cle=false");
    string many = blank; for (int i = 0; i < 70; i++) many += row("B_n" + i, "M", "", "", "", "", ""); r = Fresh("<m>" + many + "</m>"); Ok(CustomSettings.Count == CustomSettings.kMaxPerMod && r.Problems.Count == 10, "reglages : " + CustomSettings.kMaxPerMod + " au plus par mod");
    Fresh(null); FakeResources.Locale = locale; Store.sSettings = null;
  }
  static void Attractions() {
    EmotionText.Source = k => k;
    string locale = FakeResources.Locale; FakeResources.Locale = "fr-fr"; var r = Fresh(File.ReadAllText("Exemple_Attirances.xml"));
    var night = CustomTastes.Find(TasteRules.IdOf("exemple_nuit_vampires")); var hero = CustomTastes.Find(TasteRules.IdOf("Exemple_Uniforme")); var handy = CustomTastes.Find(TasteRules.IdOf("Exemple_Bricolage"));
    Ok(r.Problems.Count == 0 && CustomTastes.Count == 4 && night.Name == "les vampires" && night.Short == "Vampires" && night.Group == TasteRules.OtherGroup && night.Title == "Créatures de la nuit" && night.Occults[0] == 4 && hero.Group == 4 && hero.Careers.Length == 3 && hero.Traits.Length == 1 && handy.Level == 6 && handy.Skills.Length == 2, "attirances ajoutees : lues depuis l'exemple, en francais : " + Problems(r));
    var life = CustomTastes.Pages(4, false); var others = CustomTastes.Pages(5, false); int shown = 0; foreach (var p in life) shown += p.Tastes.Length;
    Ok(life.Count == 2 && life[0].Tastes.Length == 8 && shown == 11 && others.Count == 1 && others[0].Tastes.Length == 2 && CustomTastes.Pages(5, true).Count == 0 && CustomTastes.Pages(2, true).Count == 0 && CustomTastes.Pages(4, true).Count == 2 && CustomTastes.Pages(3, true)[0].Tastes.Length == 8 && CustomTastes.ForTeen(hero.Id) && CustomTastes.ForTeen(handy.Id) && !CustomTastes.ForTeen(night.Id), "attirances ajoutees : pages de la grille, et un ado n'a que caractere et talents");
    Func<string, string, string, string, string, string> row = (key, cat, name, rules, random) => "<CustomTaste><Key>" + key + "</Key><Category>" + cat + "</Category><Name>" + name + "</Name><Traits>" + rules + "</Traits><SkillLevel></SkillLevel><Occults></Occults><Random>" + random + "</Random><If></If></CustomTaste>";
    string blank = row("", "", "", "", ""), off = row("B_6", "Nuit", "N", "", "Off").Replace("<Occults>", "<Occults>Vampire"), level = row("B_7", "Nuit", "N", "", "").Replace("<SkillLevel>", "<SkillLevel>11");
    r = Fresh("<m>" + blank + row("SansTiret", "Life", "N", "", "") + row("B_1", "", "N", "", "") + row("B_2", "Life", "", "", "") + row("B_3", "Life", "N", "", "Peut-etre") + row("B_4", "Look", "N", "", "Off") + row("B_5", "Life", "N", "Nimporte, Brave, 12, 0xABCDEF0123", "Off") + row("b_5", "Life", "N", "", "") + off + level + "</m>");
    Ok(CustomTastes.Count == 1 && r.Problems.Count == 10 && CustomTastes.All[0].Traits.Length == 2, "attirances mal decrites : refusees et expliquees : " + Problems(r));
    string setting = "<CustomSetting><Key></Key><Mod></Mod><Name></Name><Default></Default></CustomSetting><CustomSetting><Key>B_Actif</Key><Mod>M</Mod><Name>N</Name><Default>true</Default></CustomSetting>", file = "<m>" + setting + blank + row("B_8", "Life", "N", "Brave", "Like").Replace("<If>", "<If>B_Actif") + "</m>";
    Fresh(file); bool there = CustomTastes.Count == 1; SettingApi.Set("B_Actif", "false"); bool gone = CustomTastes.Count == 0; SettingApi.Set("B_Actif", "true"); Ok(there && gone && CustomTastes.Count == 1, "attirance : suit un reglage <If>");
    Fresh(null); Ok(CustomTastes.Count == 0, "attirances : mod retire"); FakeResources.Locale = locale; Store.sSettings = null;
  }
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
    Settings();
    Attractions();
    r = Load(null);
    EmotionText.Source = k => k == "MapReport" ? "%1|%2|%3|%5|%6|%7|%8|%4" : k;
    typeof(EmotionMap).GetMethod("Report", A).Invoke(null, new object[] { r });
    var waiting = (List<string>)typeof(EmotionsTS3.Main).GetField("sWaiting", A).GetValue(null);
    Ok(waiting.Count == 1 && waiting[0] == "274|0|0|0|0|0|0|", "rapport garde tant que le panneau des notifications n'existe pas : " + string.Join(" ; ", waiting.ToArray()));
    return fail;
  }
}
