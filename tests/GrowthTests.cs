using System;
using System.Collections.Generic;
using System.IO;
using EmotionsTS3;
static class GrowthTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static List<float> V(params float[] v) { return new List<float>(v); }

  static int Main() {
    // ----- Points -----
    float x = 0; for (int i = 0; i < 1000; i++) x = GrowthRules.Move(x, 5); Ok(x <= 100 && x > 95, "jamais plus de 100");
    Ok(GrowthRules.Move(80, 5) - 80 < 3 && 80 - GrowthRules.Move(80, -5) == 5, "de plus en plus lent vers les extremes, facile a perdre");
    Ok(GrowthRules.Side(50) == 1 && GrowthRules.Side(-50) == -1 && GrowthRules.Side(49) == 0, "point fort, point faible");
    bool all = true; foreach (Deed d in Enum.GetValues(typeof(Deed))) { bool any = false; foreach (float f in GrowthRules.Of(d).By) any |= f != 0; all &= any; } Ok(all, "chaque acte compte");
    bool known = true; foreach (FamilyRule r in FamilyRules.All) if (GrowthRules.OfTalk(r.Id, true) == null && r.Id != FamilyRules.Encourage && r.Id != FamilyRules.Proud && r.Id != FamilyRules.AskAttention) known = false; Ok(known, "les conversations de famille forment le caractere");

    // ----- Effets -----
    var none = V(0, 0, 0, 0, 0); var calm = V(0, 0, 0, 100, 0); var mild = V(0, 0, 40, 40, 0); var hot = V(0, 0, 0, -100, 0);
    bool flat = true; foreach (Emotion e in Enum.GetValues(typeof(Emotion))) if (GrowthRules.Feel(none, e, true) != 1f || GrowthRules.Feel(none, e, false) != 1f) flat = false; Ok(flat && GrowthRules.Contagion(none, true) == 1f && GrowthRules.Guilt(none) == 1f && GrowthRules.Crisis(none) == 0f, "ancien Sim : rien ne change");
    Ok(GrowthRules.Feel(calm, Emotion.Angry, false) < 1 && GrowthRules.Feel(hot, Emotion.Angry, false) > 1, "maitrise de soi : moins de colere");
    Ok(GrowthRules.Feel(mild, Emotion.Angry, false) < 1 && GrowthRules.Feel(mild, Emotion.Angry, true) == 1f && GrowthRules.Contagion(mild, true) == 1f, "adulte : seules les valeurs marquees restent");
    Ok(GrowthRules.Crisis(calm) < 0 && GrowthRules.Crisis(hot) > 0, "maitrise de soi : moins de crises");
    Ok(GrowthRules.Talk(V(0, 100, 0, 0, 0), FamilyRules.Of(FamilyRules.AskFreedom)) > 10 && GrowthRules.Talk(V(0, 100, 0, 0, 0), FamilyRules.Of(FamilyRules.Confide)) == 0, "ado responsable : la liberte s'obtient mieux");
    Ok(GrowthRules.Strongest(V(64, -64, 0, 0, 0)) == -1 && GrowthRules.Strongest(V(66, -80, 0, 0, 70)) == 1, "age adulte : la valeur la plus marquee, bonne ou mauvaise");

    // ----- Questions -----
    var ids = new HashSet<int>(); bool sound = true, apart = true; var up = new bool[5]; var down = new bool[5]; int small = 0;
    foreach (Question q in QuestionRules.All) {
      if (!ids.Add(q.Id) || q.Answers.Length != 3 || QuestionRules.Of(q.Id) != q) sound = false;
      if (!q.ForChild && !q.ForTeen) small++;
      if ((q.Id > 100) != (!q.ForChild && !q.ForTeen)) sound = false;
      foreach (Answer a in q.Answers) {
        float sum = 0; for (int i = 0; i < 5; i++) { sum += Math.Abs(a.Growth.By[i]); up[i] |= a.Growth.By[i] >= 5; down[i] |= a.Growth.By[i] <= -5; }
        if (sum < 3 || a.Kid == Emotion.Flirty || EmotionResolver.Public(a.Kid) != a.Kid) apart = false;
      }
    }
    Ok(sound && ids.Count == 26 && small == 10, "seize questions et dix situations de bambin, trois reponses chacune");
    Ok(apart, "chaque reponse forme le caractere, sans emotion d'adulte");
    Ok(Array.TrueForAll(up, b => b) && Array.TrueForAll(down, b => b), "les cinq valeurs peuvent monter et baisser par les reponses");

    var v = new QuestionView(); v.Hour = 12; var recent = new List<int>();
    Func<int, bool> can = id => QuestionRules.Find(v, recent).Exists(q => q.Id == id);
    Ok(can(2) && can(9) && !can(1) && !can(8) && !can(101), "enfant a midi : pas de soiree, pas de peur du noir");
    v.Hour = 20; Ok(can(8), "le soir : la peur du noir"); v.Hour = 12;
    v.Toddler = true; Ok(QuestionRules.Find(v, recent).TrueForAll(q => q.Id > 100) && can(101) && !can(106) && !can(109), "bambin : ses propres situations");
    v.ParentMood = Emotion.Sad; Ok(QuestionRules.Find(v, recent).Count == 1 && can(109), "parent triste : le doudou d'abord"); recent.Add(109); Ok(!can(109) && can(101), "pas deux fois de suite"); recent.Clear();
    v.ParentMood = Emotion.Lonely; Ok(can(109), "parent seul : le doudou aussi");
    v = new QuestionView(); v.Hour = 12; v.Trust = 80; v.ParentMood = Emotion.Guilty; Ok(can(15), "parent coupable : l'enfant s'inquiete"); v.ParentMood = Emotion.Fine; v.KidMood = Emotion.Lonely; Ok(can(12), "enfant seul : il doute"); v.KidMood = Emotion.Guilty; Ok(can(12), "enfant coupable : il doute"); v.KidMood = Emotion.Proud; Ok(!can(12), "enfant fier : rien a demander de tel");
    FamilyView fam = new FamilyView(); fam.Trust = 60; fam.ParentTrust = 50; Func<Emotion, int, bool> fits = (e, id) => { fam.KidMood = e; return FamilyRules.Fits(FamilyRules.Of(id), fam); };
    Ok(fits(Emotion.Guilty, FamilyRules.Listen) && fits(Emotion.Lonely, FamilyRules.Listen) && fits(Emotion.Lonely, FamilyRules.AskAttention) && !fits(Emotion.Guilty, FamilyRules.Proud) && fits(Emotion.Proud, FamilyRules.Proud), "coupable et seul se reconfortent, fier se felicite");
    Func<Emotion, int, float> odds = (e, id) => { fam.KidMood = e; return FamilyRules.Chance(FamilyRules.Of(id), fam, 0f); }; Ok(odds(Emotion.Lonely, FamilyRules.Listen) > odds(Emotion.Fine, FamilyRules.Listen) && odds(Emotion.Guilty, FamilyRules.Punish) < odds(Emotion.Fine, FamilyRules.Punish), "seul ou coupable : ecouter aide, punir non");
    Ok(GrowthRules.Feel(V(0, 0, 100, 0, 0), Emotion.Guilty, false) > 1 && GrowthRules.Feel(V(0, 0, -100, 0, 0), Emotion.Guilty, false) < 1, "empathie : on s'en veut plus, ou moins");
    v = new QuestionView(); v.Teen = true; v.Hour = 12; v.Trust = 80; Ok(can(1) && !can(16) && !can(8) && !can(10), "ado : ses questions");
    v.Phase = CrisisPhase.Revolt; Ok(QuestionRules.Find(v, recent).TrueForAll(q => q.Id == 7), "revolte : « Tu ne comprends rien ! »"); v.Phase = CrisisPhase.Distance; Ok(QuestionRules.Find(v, recent).TrueForAll(q => q.Id == 16), "repli : le silence");
    // Il reste toujours une question ordinaire, meme quand les cinq dernieres sont exclues.
    bool left = true; foreach (int age in new[] { 0, 1, 2 }) { var w = new QuestionView(); w.Hour = 12; w.Trust = 80; w.Toddler = age == 0; w.Teen = age == 2; var seen = new List<int>(); for (int n = 0; n < 60; n++) { var f = QuestionRules.Find(w, seen); if (f.Count == 0) { left = false; break; } seen.Add(f[0].Id); while (seen.Count > QuestionRules.Memory) seen.RemoveAt(0); } } Ok(left, "toujours de quoi demander");
    Answer best = QuestionRules.Of(3).Answers[0]; Ok(QuestionRules.Learned(best, false).By[2] == best.Growth.By[2] / 2 && QuestionRules.Learned(best, true).By[2] == best.Growth.By[2], "mal recue : on apprend moitie moins");
    Ok(QuestionRules.Felt(best, false).Trust < 0 && QuestionRules.Felt(best, false).Resent > 0 && QuestionRules.Felt(best, true).Trust > 0, "mal recue : elle froisse");
    // 600 jours de jeu, un passage toutes les dix minutes entre 7 h et 22 h, 2 % de chance a chaque enfant.
    Func<float, int, double> every = (days, kids) => { var rnd = new Random(7); double last = -1000; int n = 0; for (int t = 0; t < 600 * 144; t++) { double h = t / 6.0; if (h % 24 < 7 || h % 24 >= 22 || h - last < QuestionRules.Gap(days)) continue; for (int k = 0; k < kids; k++) if (rnd.NextDouble() < 0.02) { last = h; n++; break; } } return 600.0 / n; };
    double one = every(2, 1), three = every(2, 3); Ok(one > 1.8 && one < 2.4 && three > 1.5 && three < 2.2 && every(5, 1) > 4, "une question tous les deux jours environ : " + one.ToString("0.0") + " avec un enfant, " + three.ToString("0.0") + " avec trois");

    Ok(GrowthRules.Step(-100, 20) == 0 && GrowthRules.Step(0, 20) == 20 && GrowthRules.Step(100, 20) == 40 && GrowthRules.Step(1, 20) == 21 && GrowthRules.Step(-1, 20) == 19 && GrowthRules.Step(50, 20) == 30, "jauges : zero au milieu, un point se voit deja");
    bool drawn = true; for (int i = 0; i <= 40; i++) drawn &= File.Exists("icons/emotionsts3_growth_gauge_" + i + ".png"); for (int i = 0; i < 5; i++) foreach (string k in new[] { "value_", "high_", "low_" }) drawn &= File.Exists("icons/emotionsts3_growth_" + k + i + ".png"); Ok(drawn, "toutes les images sont la");
    // ----- Textes -----
    string missing = "";
    foreach (string lang in new[] { "fr", "en", "sp" }) {
      var keys = new HashSet<string>(); foreach (string line in File.ReadAllLines("strings/" + lang + ".txt")) { int eq = line.IndexOf('='); if (eq > 0) keys.Add(line.Substring(0, eq)); }
      var need = new List<string> { "GrowthNow", "GrowthKept", "GrowthOf", "GrowthTitle", "GrowthSee", "GrowthTraits", "GrowthNoTrait", "GrowthHint", "GrowthEarned", "GrowthStep", "KidAskPhone", "KidAskBad0", "KidAskBad1", "KidAskBad2", "KidAskBad3", "KidAskBadSmall" };
      for (int i = 0; i < 5; i++) foreach (string k in new[] { "Value", "ValueTip", "MarkHigh", "MarkLow", "MarkTipHigh", "MarkTipLow", "ValueHigh", "ValueLow", "EvolveHigh", "EvolveLow" }) need.Add(k + i);
      foreach (Question q in QuestionRules.All) { need.Add("KidAsk" + q.Id); foreach (char c in "ABC") { need.Add("KidAsk" + q.Id + c); need.Add("KidAskDone" + q.Id + c); } }
      foreach (string k in need) if (!keys.Contains(k)) missing += lang + ":" + k + " ";
    }
    Ok(missing == "", "textes complets " + missing);
    Console.WriteLine(fail + " echec(s)");
    return fail;
  }
}
