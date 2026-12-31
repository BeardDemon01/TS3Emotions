using System;
using System.Collections.Generic;
using EmotionsTS3;
static class ActionTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static bool Adult(Emotion e) { return EmotionResolver.Public(e) != e; }
  static int Main() {
    bool all = true, honest = true, suited = true, inOrder = true, useful = true, minors = true;
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      SoloRule r = ActionRules.Solo(e);
      if ((r != null) != (e != Emotion.Fine) || r != null && r.Emotion != e) all = false;
      if (r == null) continue;
      if (r.Calm >= 1f && r.Gives == Emotion.Fine || r.Gives != Emotion.Fine && (r.Weight <= 0 || r.Hours <= 0)) honest = false;
      if (!Adult(e) && (Adult(r.Gives) || Adult(r.Room)) || Adult(r.Room)) suited = false;
    }
    Ok(all, "une action en solo pour chacune des 20 emotions, aucune pour Fine");
    Ok(honest, "chaque action en solo a un effet");
    Ok(suited, "une emotion tout public ne donne jamais une emotion d'adulte");
    foreach (ActionKind k in Enum.GetValues(typeof(ActionKind))) {
      ActionRule r = ActionRules.Of(k);
      if (r.Kind != k) inOrder = false;
      if (r.Gives == Emotion.Fine ? r.Soothes.Length == 0 : r.Weight <= 0) useful = false;
      if (r.Soothes.Length > 0 && (r.Calm >= 1f || r.Calm <= 0f) || r.Calms(r.Gives)) useful = false;
      if (Adult(r.Gives)) minors = false;
    }
    Ok(inOrder, "table des activites dans l'ordre de ActionKind");
    Ok(useful, "chaque activite donne ou apaise quelque chose, sans se contredire");
    Ok(minors, "aucune activite ne donne une emotion d'adulte");

    // Une action qui prolonge une emotion ne doit pas suffire a l'entretenir indefiniment.
    var s = new ResolverSettings(); bool fades = true;
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      SoloRule r = ActionRules.Solo(e); if (r == null || r.Gives != e) continue;
      float score = 0; Emotion cur = Emotion.Fine;
      for (float h = 0; h < ActionRules.SoloCooldown; h += 1f / 6) {
        var l = new List<Contribution>(); if (h < r.Hours) l.Add(new Contribution("x", e, r.Weight * 1.5f, false)); // 1.5 : trait favorable
        var x = EmotionResolver.Resolve(l, cur, score, 1f / 6, s); cur = x.Primary; score = x.Score;
      }
      if (cur != Emotion.Fine) { fades = false; Console.WriteLine("  " + e + " " + score); }
    }
    Ok(fades, "l'emotion prolongee est retombee avant de pouvoir recommencer");

    var c = new ActionClock(); int n = 0;
    for (int m = 0; m < 29; m++) if (c.Tick(1, 0, 100 + m / 60f, 30, 6)) n++;
    Ok(n == 0, "29 minutes de sport : trop court");
    for (int m = 29; m < 120; m++) if (c.Tick(1, 0, 100 + m / 60f, 30, 6)) n++;
    Ok(n == 1, "deux heures de sport : un seul effet");
    Ok(!c.Tick(1, 0, 110, 30, 6) && !c.Tick(1, 0, 110.2f, 30, 6) && c.Tick(1, 0, 110.6f, 30, 6), "nouvelle seance plus tard : il faut de nouveau 30 minutes");
    Ok(c.Tick(2, 1, 100, 0, 6) && !c.Tick(2, 1, 103, 0, 6) && c.Tick(2, 1, 106.5f, 0, 6), "geste ponctuel : effet immediat, puis une pause");
    Ok(c.Tick(3, 1, 100, 0, 6), "chaque Sim a son propre delai");
    c.Use(4, 8, 100, 12); Ok(!c.Ready(4, 8, 111) && c.Ready(4, 8, 112) && c.Ready(4, 9, 101), "action en solo : une fois toutes les 12 h par emotion");
    c.Reset(); Ok(c.Ready(4, 8, 5), "autre partie : delais oublies");

    c.Reset(); Ok(c.Tick(5, (int)ActionKind.Read, 100, ActionRules.Of(ActionKind.Read).Minutes, 6), "lecture : le jeu ne la signale qu'une fois, cela suffit");

    ActionKind g;
    Ok(ActionRules.FromSocial("Friendly Hug", out g) && g == ActionKind.Hug && ActionRules.FromSocial("Tell Joke", out g) && g == ActionKind.Joke && !ActionRules.FromSocial("Chat", out g) && !ActionRules.FromSocial("", out g), "gestes reconnus");
    return fail;
  }
}
