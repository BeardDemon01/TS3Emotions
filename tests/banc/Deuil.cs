// GriefBench : le deuil en etapes avec les vrais moodlets du jeu, dans le monde minimal de Monde.cs.
using System; using System.Collections.Generic; using System.Reflection;
using Sims3.Gameplay.Actors; using Sims3.Gameplay.ActorSystems; using Sims3.Gameplay.CAS; using Sims3.SimIFace; using Sims3.SimIFace.CAS; using EmotionsTS3;
static class GriefBench {
  static BuffInstance Put(Sim sim, BuffNames n, SimDescription dead, Origin origin) {
    var d = new Buff.BuffData(); d.mBuffGuid = n; d.mBuffName = n.ToString(); d.mEffectValue = -30; d.mAxisEffected = MoodAxis.Happy; d.mTimeoutSimMinutes = 2880; d.mProductVersion = ProductVersion.BaseGame;
    BuffInstance b;
    if (n == BuffNames.Mourning) { var m = new BuffMourning.BuffInstanceMourning(new BuffMourning(d), n, -30, 2880); m.MissedSim = dead; b = m; }
    else { var h = new BuffHeartBroken.BuffInstanceHeartBroken(new BuffHeartBroken(d), n, -30, 2880); h.MissedSim = dead; b = h; }
    b.mBuffOrigin = origin; sim.BuffManager.mValues[(ulong)n] = b; return b;
  }
  static void Kill(Sim s) { Monde.Set(s.SimDescription, "mDeathStyle", SimDescription.DeathType.Burn); }
  static SimState St(Sim s) { return Store.Get(s.SimDescription.SimDescriptionId); }
  static GriefStage Stage(Sim s) { var l = St(s).Griefs; return l.Count == 0 ? GriefStage.None : (GriefStage)l[0].Stage; }
  static Sim sim, ann;
  static void Begin() { Monde.New(); sim = Monde.NewSim(null, CASAgeGenderFlags.Adult); ann = Monde.NewSim(null, CASAgeGenderFlags.Adult); Monde.Know(sim, ann, 80f); }
  static void Live(float hours) { for (float h = 0; h < hours; h += 0.5f) { Monde.Wait(0.5f); EmotionEngine.Update(sim); } }
  static float Left() { return St(sim).Griefs[0].Until - EmotionEngine.Now(); }

  static string Say() { var s = St(sim); return Stage(sim) + ", " + (Emotion)s.Emotion + " " + s.Level + " (" + s.Cause + "), " + s.Memories.Count + " souvenir"; }

  static int Main() {
    Monde.Open(); typeof(EmotionMap).GetField("sMap", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new Dictionary<ulong, MapEntry> { { (ulong)BuffNames.Mourning, new MapEntry { Emotion = Emotion.Sad, Weight = 6 } }, { (ulong)BuffNames.HeartBroken, new MapEntry { Emotion = Emotion.Sad, Weight = 6 } } });
    EmotionsTS3.Main.kDreamChance = 0; EmotionsTS3.Main.kLibido = false; EmotionsTS3.Main.kNpcReactions = false; var death = Origin.FromWitnessingDeath;

    Begin(); EmotionEngine.Update(sim); Kill(ann); Put(sim, BuffNames.Mourning, ann.SimDescription, death); EmotionEngine.Update(sim);
    Monde.Ok(Stage(sim) == GriefStage.Denial && St(sim).Emotion == (int)Emotion.Dazed && St(sim).Memories.Count == 1, "une perte : d'abord le deni, et un souvenir (" + (Emotion)St(sim).Emotion + ")");
    Live(13); Monde.Ok(Stage(sim) == GriefStage.Anger, "puis la colere"); Live(8); Monde.Ok(St(sim).Emotion == (int)Emotion.Angry && St(sim).Secondary == (int)Emotion.Sad, "en colere, et triste dessous");
    Live(20); Monde.Ok(Stage(sim) == GriefStage.Sorrow && St(sim).Emotion == (int)Emotion.Sad, "puis la tristesse");
    sim.BuffManager.mValues.Remove((ulong)BuffNames.Mourning); Live(24); Monde.Ok(Stage(sim) == GriefStage.Sorrow && St(sim).Emotion == (int)Emotion.Sad, "le moodlet du jeu est parti : le deuil continue");
    Live(44); Monde.Ok(Stage(sim) == GriefStage.Peace && St(sim).Feelings.Exists(f => f.Emotion == (int)Emotion.Relieved), "puis la paix, et un soulagement"); Live(20); Monde.Ok(St(sim).Emotion == (int)Emotion.Nostalgic, "ensuite nostalgique : " + Say());
    Live(30); Monde.Ok(St(sim).Griefs.Count == 0 && St(sim).Memories.Count == 1, "enfin, plus rien que le souvenir");

    Begin(); EmotionEngine.Update(sim); Kill(ann); Put(sim, BuffNames.Mourning, ann.SimDescription, death); EmotionEngine.Update(sim); EmotionsTS3.Main.kGriefLength = 0.1f; Live(160);
    Monde.Ok(Stage(sim) == GriefStage.Done && St(sim).Level == 0, "moodlet plus long que le deuil : il ne le fait pas recommencer : " + Say()); EmotionsTS3.Main.kGriefLength = 1f;

    // Une sauvegarde d'avant les etapes
    Begin(); Kill(ann); Put(sim, BuffNames.Mourning, ann.SimDescription, death); var s = St(sim); s.Memories.Add(new MemoryEntry { Kind = (int)MemoryKind.Death, OtherId = ann.SimDescription.SimDescriptionId, OtherName = "Ann", Emotion = (int)Emotion.Sad, Strength = 10, Hour = EmotionEngine.Now() - 30 });
    s.Griefs = null; s.Emotion = (int)Emotion.Sad; s.Level = 2; s.Score = 4.8f; s.LastUpdate = EmotionEngine.Now(); EmotionEngine.Update(sim);
    Monde.Ok(Stage(sim) == GriefStage.Sorrow && St(sim).Emotion == (int)Emotion.Sad && Left() > 70 && Left() <= 72 && St(sim).Memories.Count == 1, "ancienne sauvegarde : le deuil reprend a la tristesse, sans revenir au deni");
    Begin(); Kill(ann); var broken = Put(sim, BuffNames.HeartBroken, ann.SimDescription, death); s = St(sim); s.Emotion = (int)Emotion.Sad; s.Level = 2; s.Score = 4.8f; s.Cause = "Coeur brise"; EmotionText.Moodlet(sim, broken); var texts = (Dictionary<string, string>)typeof(EmotionText).GetField("sCache", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); foreach (var k in new List<string>(texts.Keys)) if (k.StartsWith("buff" + broken.BuffGuid)) texts[k] = s.Cause; // le banc n'a pas les textes du jeu
    EmotionEngine.Update(sim);
    Monde.Ok(Stage(sim) == GriefStage.Sorrow && s.Griefs[0].Bond == GriefRules.Partner && s.Memories.Count == 1, "ancienne sauvegarde : un veuf aussi, et il garde enfin le souvenir de sa perte : " + Say());

    Begin(); Put(sim, BuffNames.HeartBroken, ann.SimDescription, Origin.None); EmotionEngine.Update(sim); Monde.Ok(St(sim).Griefs.Count == 0 && St(sim).Memories.Count == 0 && St(sim).Emotion == (int)Emotion.Sad, "une rupture n'est pas un deuil");
    Begin(); Put(sim, BuffNames.Mourning, null, death); EmotionEngine.Update(sim); Monde.Ok(St(sim).Griefs.Count == 0 && St(sim).Emotion == (int)Emotion.Sad, "moodlet sans nom : triste, comme avant");

    Begin(); Kill(ann); var m = (BuffMourning.BuffInstanceMourning)Put(sim, BuffNames.Mourning, ann.SimDescription, death); EmotionEngine.Update(sim); float left = Left();
    Grief.OnReceived(St(sim), "Friendly Hug"); Grief.OnReceived(St(sim), "Friendly Hug"); Grief.OnReceived(St(sim), "Insult"); Monde.Ok(Math.Abs(left - Left() - 4) < 0.01, "un calin aide, une fois toutes les six heures"); left = Left();
    m.HasBeenConsoled = true; EmotionEngine.Update(sim); EmotionEngine.Update(sim); Monde.Ok(Stage(sim) == GriefStage.Anger && Left() > 23.9f, "le reconfort du jeu fait avancer, une seule fois");
    St(sim).Shift(1000); var g = St(sim).Griefs[0]; Monde.Ok(Math.Abs(g.Until - g.Since - 24) < 0.01 && g.Since > 1000, "voyage : les heures suivent"); St(sim).Shift(-1000);
    sim.BuffManager.mValues.Clear(); Monde.Set(ann.SimDescription, "mDeathStyle", SimDescription.DeathType.None); EmotionEngine.Update(sim); Monde.Ok(St(sim).Griefs.Count == 0 && St(sim).Feelings.Exists(f => f.Emotion == (int)Emotion.Relieved), "le disparu revient : fin du deuil");

    Begin(); EmotionEngine.Update(sim); sim.SimDescription.TraitManager.mValues[(ulong)TraitNames.HotHeaded] = null; Monde.Ok(Grief.Hours(sim, GriefStage.Anger, 1) == 48 && Grief.Hours(sim, GriefStage.Denial, 1) == 6, "tete brulee : vite en colere, et pour longtemps");

    Begin(); EmotionEngine.Update(sim); Kill(ann); Put(sim, BuffNames.HeartBroken, ann.SimDescription, death); EmotionEngine.Update(sim);
    for (int i = 0; i < 10; i++) { var x = Monde.NewSim(null, CASAgeGenderFlags.Adult); Kill(x); Put(sim, BuffNames.Mourning, x.SimDescription, death); EmotionEngine.Update(sim); EmotionEngine.Update(sim); }
    Monde.Ok(St(sim).Griefs.Count == 6 && St(sim).Griefs.Exists(x => x.OtherId == ann.SimDescription.SimDescriptionId), "dix pertes : six deuils, et celui de l'etre aime reste");
    Save.Read(Save.Write()); Monde.Ok(Save.Lost.Count == 0 && St(sim).Griefs.Count == 6 && St(sim).GriefKnown, "enregistre puis relu");

    Begin(); EmotionsTS3.Main.kGriefStages = false; Kill(ann); Put(sim, BuffNames.Mourning, ann.SimDescription, death); EmotionEngine.Update(sim); Monde.Ok(St(sim).Griefs.Count == 0 && St(sim).Emotion == (int)Emotion.Sad && St(sim).Memories.Count == 1, "reglage coupe : comme avant");
    return Monde.Failed;
  }
}
