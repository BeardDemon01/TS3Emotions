using System;
using System.Collections.Generic;
using EmotionsTS3;
static class T {
  static int fail; static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static readonly ResolverSettings S = new ResolverSettings();
  static float H(GriefStage s, int bond) { return GriefRules.Hours(s, bond, 1f, 1f, 1f); }
  static EmotionResult At(GriefStage s, int bond, float p) { var l = new List<Contribution>(); GriefRules.Feel(s, bond, p, "x", l); return EmotionResolver.Resolve(l, Emotion.Fine, 0, 0, S); }

  // Un deuil entier, calcule toutes les dix minutes : les emotions dans l'ordre ou elles apparaissent.
  static string Story(int bond) {
    string seen = ""; Emotion e = Emotion.Fine; float score = 0;
    for (GriefStage s = GriefStage.Denial; s < GriefStage.Done; s++) {
      float length = H(s, bond);
      for (float h = 0; h < length; h += 1f / 6) { var l = new List<Contribution>(); GriefRules.Feel(s, bond, h / length, "x", l); var r = EmotionResolver.Resolve(l, e, score, 1f / 6, S); if (r.Primary != e) seen += " " + r.Primary; e = r.Primary; score = r.Score; }
    }
    return seen;
  }

  static int Main() {
    float all = 0; for (GriefStage s = GriefStage.Denial; s < GriefStage.Done; s++) all += H(s, GriefRules.Close);
    Ok(all == 156, "un proche : six jours et demi en tout");
    Ok(H(GriefStage.Anger, GriefRules.Distant) < H(GriefStage.Anger, GriefRules.Close) && H(GriefStage.Anger, GriefRules.Close) < H(GriefStage.Anger, GriefRules.Partner), "plus le lien est fort, plus le deuil dure");
    Ok(GriefRules.Hours(GriefStage.Sorrow, 1, 1f, 100f, 1f) == 180 && GriefRules.Hours(GriefStage.Denial, 0, 0.6f, 0.01f, 0.01f) == 2, "traits extremes : jamais sans fin, ni instantane");
    Ok(H(GriefStage.None, 1) == 0 && H(GriefStage.Done, 1) == 0 && H(GriefStage.Sorrow, 99) == H(GriefStage.Sorrow, 2) && H(GriefStage.Sorrow, -1) == H(GriefStage.Sorrow, 0), "valeurs hors limites");
    foreach (int bond in new[] { 0, 1, 2 }) { string s = Story(bond); Ok(s == " Dazed Angry Sad Nostalgic", "lien " + bond + " :" + s); }
    Ok(At(GriefStage.Anger, 1, 0).Secondary == Emotion.Sad, "la colere laisse voir la tristesse");
    Ok(At(GriefStage.Sorrow, 2, 0).Level == 3 && At(GriefStage.Sorrow, 1, 0).Level == 2 && At(GriefStage.Sorrow, 0, 1).Level == 1, "la tristesse : au plus fort pour l'etre aime, puis plus legere");
    Ok(At(GriefStage.Peace, 1, 0).Level == 1 && At(GriefStage.Peace, 0, 1).Level <= 1, "la paix reste douce");
    var none = new List<Contribution>(); GriefRules.Feel(GriefStage.Done, 1, 0, "x", none); Ok(none.Count == 0, "deuil termine : plus rien");
    return fail;
  }
}
