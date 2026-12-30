using System;
using System.Collections.Generic;
using EmotionsTS3;
static class T {
  static int fail; static ResolverSettings S = new ResolverSettings();
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static List<Contribution> L(params object[] a) { var l = new List<Contribution>(); for (int i = 0; i < a.Length; i += 3) l.Add(new Contribution(a[i].ToString(), (Emotion)a[i], Convert.ToSingle(a[i+1]), (bool)a[i+2])); return l; }
  static EmotionResult R(List<Contribution> l, Emotion p, float ps, float h) { return EmotionResolver.Resolve(l, p, ps, h, S); }
  static int Main() {
    Ok(R(L(), Emotion.Fine, 0, 0).Primary == Emotion.Fine, "rien : serein");
    var r = R(L(Emotion.Happy,1,true, Emotion.Happy,1,true, Emotion.Happy,1,true, Emotion.Happy,3,true, Emotion.Happy,3,true), Emotion.Fine, 0, 0);
    Ok(r.Primary == Emotion.Happy && r.Level == 1, "le confort seul plafonne au niveau 1");
    r = R(L(Emotion.Happy,3,true, Emotion.Sad,6,false), Emotion.Fine, 0, 0);
    Ok(r.Primary == Emotion.Sad && r.Level == 3, "un beau decor n'efface pas un deuil");
    r = R(L(Emotion.Sad,3,false, Emotion.Angry,3.2,false), Emotion.Sad, 3, 0.1f);
    Ok(r.Primary == Emotion.Sad && r.Secondary == Emotion.Angry, "pas de bascule pour un petit ecart, sentiment mele");
    Ok(R(L(Emotion.Sad,3,false, Emotion.Angry,4,false), Emotion.Sad, 3, 0.1f).Primary == Emotion.Angry, "bascule si nettement plus fort");
    r = R(L(), Emotion.Angry, 6, 1.5f); Ok(r.Primary == Emotion.Angry && r.Level == 2 && r.Lingering, "la colere retombe peu a peu");
    Ok(R(L(), Emotion.Angry, 6, 6f).Primary == Emotion.Fine, "puis disparait");
    float sc = 6; Emotion e = Emotion.Angry; int n = 0; while (e != Emotion.Fine && n < 1000) { r = R(L(), e, sc, 1f/6); sc = r.Score; e = r.Primary; n++; }
    Ok(n > 20 && n < 30, "meme retombee avec des mises a jour de 10 min (" + n + " pas)");
    Ok(R(L(Emotion.Happy,4,false, Emotion.Flirty,3,false), Emotion.Fine,0,0).Primary == Emotion.Flirty, "une emotion precise passe avant la joie");
    Ok(EmotionResolver.Habituation(8) < 0.4f, "accoutumance");
    Ok(EmotionResolver.MemoryStrength(10, 200) >= 3f && EmotionResolver.MemoryStrength(3, 21) < 0.5f, "souvenirs forts durables, petits oublies");
    return fail;
  }
}
