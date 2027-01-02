using System;
using System.Collections.Generic;
using EmotionsTS3;
static class LittleTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }

  static int Main() {
    var baby = new HashSet<Emotion>(); var toddler = new HashSet<Emotion>(); bool stable = true;
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      Emotion b = LittleRules.Suit(e, true), t = LittleRules.Suit(e, false); if (b != Emotion.Fine) baby.Add(b); if (t != Emotion.Fine) toddler.Add(t);
      stable &= LittleRules.Suit(b, true) == b && LittleRules.Suit(t, false) == t && Emotions.Base(b) == b && Emotions.Base(t) == t;
    }
    Ok(baby.SetEquals(new[] { Emotion.Happy, Emotion.Sad, Emotion.Scared, Emotion.Uncomfortable }), "bebe : quatre emotions");
    Ok(toddler.Count == 10 && baby.IsSubsetOf(toddler), "bambin : dix emotions"); Ok(stable, "une emotion adaptee le reste");
    bool none = true; foreach (Emotion e in new[] { Emotion.Flirty, Emotion.InLove, Emotion.Jealous, Emotion.Desire, Emotion.Craving, Emotion.Fulfilled, Emotion.Nostalgic }) none &= LittleRules.Suit(e, true) == Emotion.Fine && LittleRules.Suit(e, false) == Emotion.Fine;
    Ok(none, "rien de la seduction ni du couple, et pas d'equivalent");
    var list = new List<Contribution> { new Contribution("a", Emotion.Flirty, 9f, false), new Contribution("b", Emotion.Tense, 2f, false), new Contribution("c", Emotion.Jealous, 9f, false) };
    LittleRules.KeepSuitable(list, true); Ok(list.Count == 1 && list[0].Emotion == Emotion.Uncomfortable && list[0].Weight == 2f, "les causes d'adultes sont retirees");

    var ids = new HashSet<int>(); bool sound = true; foreach (Care c in Enum.GetValues(typeof(Care))) { CareRule r = LittleRules.Of(c); sound &= r != null && ids.Add((int)c) && r.Weight > 0 && r.Hours > 0 && LittleRules.Suit(r.Feels, false) == r.Feels && (!r.Soothes || EmotionResolver.IsPleasant(r.Feels)); }
    Ok(sound && ids.Count == LittleRules.All.Length, "chaque evenement a sa regle");
    Ok(LittleRules.Soothed(Emotion.Scared) && LittleRules.Soothed(Emotion.Sad) && !LittleRules.Soothed(Emotion.Uncomfortable), "un calin console, mais ne nourrit pas");
    Ok(LittleRules.ParentFeels(Emotion.Happy, 2, false) == Emotion.Happy && LittleRules.ParentFeels(Emotion.Sad, 2, false) == Emotion.Tense && LittleRules.ParentFeels(Emotion.Sad, 2, true) == Emotion.Fine && LittleRules.ParentFeels(Emotion.Sad, 1, false) == Emotion.Fine, "ses parents : joie, inquietude, jamais deux fois les pleurs");
    Ok(LittleRules.Distressed(Emotion.Uncomfortable, 2) && !LittleRules.Distressed(Emotion.Uncomfortable, 1) && !LittleRules.Distressed(Emotion.Happy, 2), "detresse");
    Console.WriteLine(fail == 0 ? "Tout est bon" : fail + " echec(s)"); return fail;
  }
}
