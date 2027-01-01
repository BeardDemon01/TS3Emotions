using System;
using System.Collections.Generic;
using EmotionsTS3;
static class FamilyTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static bool Grown(Emotion e) { return e == Emotion.Flirty || EmotionResolver.Public(e) != e; }

  // Une crise entiere, un jour a la fois. by : ce que les parents changent chaque jour. Renvoie sa duree et sa fin.
  static int Days(float tension, float by, out CrisisPhase last, out bool opened) {
    CrisisPhase p = CrisisPhase.Brewing; int start = 0; opened = false; last = p;
    for (int day = 1; day < 60; day++) {
      tension = FamilyRules.Clamp(tension - 4f + by);
      CrisisPhase n = FamilyRules.Next(p, day - start, day, tension);
      if (n == CrisisPhase.Opening) opened = true;
      if (n == CrisisPhase.None) { last = p; return day; }
      if (n != p) { p = n; start = day; }
    }
    return 60;
  }

  static int Main() {
    var ids = new HashSet<int>(); bool sound = true, safe = true, calm = true;
    foreach (FamilyRule r in FamilyRules.All) {
      if (!ids.Add(r.Id) || FamilyRules.Of(r.Id) != r || r.Socials.Length == 0 || r.Good == null || r.Bad == null) sound = false;
      if (r.FromParent != r.Id < 20) sound = false;
      foreach (FamilyMark m in new FamilyMark[] { r.Good, r.Bad }) if (Grown(m.Kid) || Grown(m.Parent)) safe = false;
      foreach (string s in r.Socials) if (Array.IndexOf(new string[] { "Chat", "Cheer Up", "Compliment", "Apologize", "Argue", "Punishment Scold", "Tell Dramatic Story", "Friendly Hug", "Reveal Secret" }, s) < 0) calm = false;
    }
    Ok(sound && ids.Count == 20, "vingt interactions, numeros uniques, chacune avec un geste du jeu");
    foreach (MixedFeeling m in Enum.GetValues(typeof(MixedFeeling))) { Emotion a, b; FamilyRules.Emotions(m, out a, out b); if (Grown(a) || Grown(b) || (m != MixedFeeling.None) != (a != Emotion.Fine) || a == b && a != Emotion.Fine) safe = false; }
    foreach (CrisisPhase p in Enum.GetValues(typeof(CrisisPhase))) for (int h = 0; h < 600; h += 6) if (Grown(FamilyRules.Swing(p, 7, h))) safe = false;
    Ok(safe, "aucune emotion romantique ni d'adulte entre parent et enfant");
    Ok(calm, "aucun geste violent ni seducteur");

    // Le menu suit la situation.
    var v = new FamilyView(); v.Teen = true;
    Func<int, bool> fits = id => FamilyRules.Fits(FamilyRules.Of(id), v);
    Ok(!fits(FamilyRules.Punish) && !fits(FamilyRules.MendKid) && !fits(FamilyRules.Sorry) && fits(FamilyRules.Encourage), "jour ordinaire : ni punition, ni excuses, ni paix a faire");
    v.Phase = CrisisPhase.Revolt; v.Resent = 60;
    Ok(fits(FamilyRules.Punish) && fits(FamilyRules.Leave) && fits(FamilyRules.TalkBack) && !fits(FamilyRules.MendParent) && !fits(FamilyRules.Encourage), "revolte : trop tot pour faire la paix");
    v.Phase = CrisisPhase.Opening; Ok(fits(FamilyRules.MendParent) && fits(FamilyRules.MendKid), "fin de crise : chacun peut faire le premier pas");
    bool young = true; v.Teen = false; foreach (FamilyRule r in FamilyRules.All) if (r.TeenOnly && FamilyRules.Fits(r, v)) young = false;
    Ok(young, "enfant : rien de ce qui est reserve aux ados");

    // Ce que l'autre en fait depend de l'humeur, du lien et de l'etape.
    Func<int, FamilyView, float> ch = (id, x) => FamilyRules.Chance(FamilyRules.Of(id), x, 0);
    var calmView = new FamilyView(); var angry = new FamilyView(); angry.ParentMood = Emotion.Angry; var close = new FamilyView(); close.Trust = 90; var sad = new FamilyView(); sad.KidMood = Emotion.Sad; var revolt = new FamilyView(); revolt.Phase = CrisisPhase.Revolt;
    Ok(ch(2, angry) < ch(2, calmView) && ch(2, close) > ch(2, calmView), "un parent en colere ecoute mal, la confiance aide");
    Ok(ch(2, sad) > ch(2, calmView) && ch(7, sad) < ch(7, calmView), "ado triste : l'ecouter aide, le laisser seul blesse");
    Ok(ch(3, revolt) < ch(3, calmView) && ch(7, revolt) > ch(7, calmView), "revolte : l'espace marche mieux que les regles");
    var far = new FamilyView(); far.ParentTrust = 10; far.ParentResent = 90; far.ParentMood = Emotion.Angry; Ok(ch(25, far) == 10f, "demander plus de liberte a un parent furieux : presque impossible");

    // Sentiments meles.
    var x1 = new FamilyView(); x1.Resent = 40; x1.Liking = 70; Ok(FamilyRules.KidFeels(x1) == MixedFeeling.LoveAndResent, "aimer et en vouloir");
    x1.Guilt = 40; Ok(FamilyRules.KidFeels(x1) == MixedFeeling.GuiltAndResent, "en vouloir et s'en vouloir");
    var x2 = new FamilyView(); x2.Worry = 50; x2.ParentGuilt = 50; Ok(FamilyRules.ParentFeels(x2) == MixedFeeling.WorryAndGuilt, "parent inquiet et coupable");
    Ok(FamilyRules.KidFeels(new FamilyView()) == MixedFeeling.None && FamilyRules.ParentFeels(new FamilyView()) == MixedFeeling.None, "lien ordinaire : rien de special");
    { Emotion a, b; FamilyRules.Emotions(MixedFeeling.LoveAndResent, out a, out b);
      var l = new List<Contribution>(); l.Add(new Contribution("x", a, 1.7f, false)); l.Add(new Contribution("x", b, 1.4f, false));
      var res = EmotionResolver.Resolve(l, Emotion.Fine, 0, 0, new ResolverSettings()); Ok(res.Primary == a && res.Secondary == b && res.Level == 1, "les deux emotions paraissent ensemble, au niveau 1"); }

    // Duree d'une crise.
    CrisisPhase end; bool open;
    int alone = Days(50, 0, out end, out open); Ok(open && alone >= 6 && alone <= 10, "sans rien faire : " + alone + " jours, avec une occasion de faire la paix");
    int heard = Days(50, -30, out end, out open); Ok(heard <= 2 && end == CrisisPhase.Brewing, "ecoute des le debut : desamorcee en " + heard + " jour(s)");
    int fought = Days(60, 30, out end, out open); Ok(fought > alone && fought <= 16, "disputes tous les jours : plus longue, mais elle finit (" + fought + " jours)");
    Ok(FamilyRules.CrisisChance(12, 90, 0, ParentStyle.Fair, 0) < FamilyRules.CrisisChance(12, 50, 0, ParentStyle.Unknown, 0) && FamilyRules.CrisisChance(12, 20, 80, ParentStyle.Strict, 12) > 50f && FamilyRules.CrisisChance(0, 0, 100, ParentStyle.Strict, 50) == 0f, "chance de crise : suit l'histoire du lien, 0 la coupe");

    // Education.
    Ok(FamilyRules.StyleOf(1, 0, 0, false) == ParentStyle.Unknown && FamilyRules.StyleOf(1, 5, 1, false) == ParentStyle.Strict && FamilyRules.StyleOf(6, 0, 1, false) == ParentStyle.Tender && FamilyRules.StyleOf(3, 2, 3, false) == ParentStyle.Fair && FamilyRules.StyleOf(9, 0, 0, true) == ParentStyle.Absent, "facon d'elever");
    bool light = true; foreach (ParentStyle s in Enum.GetValues(typeof(ParentStyle))) foreach (Emotion e in Enum.GetValues(typeof(Emotion))) { float t = FamilyRules.Trace(s, e); if (t < 0.8f || t > 1.2f || s == ParentStyle.Unknown && t != 1f) light = false; }
    Ok(light, "la trace a l'age adulte reste legere");
    return fail;
  }
}
