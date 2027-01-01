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
    Ok(all, "une action en solo pour chacune des 26 emotions, aucune pour Fine");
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

    // Interactions entre Sims selon l'humeur.
    bool enough = true, kind = true, safe = true; var ids = new HashSet<int>();
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      if (e == Emotion.Fine) continue;
      if (MoveRules.For(e, 1).Count < 1 || MoveRules.For(e, 3).Count < 2) enough = false;
    }
    foreach (MoveRule r in MoveRules.All) {
      if (!ids.Add(r.Id) || r.Basic || MoveRules.Of(r.Id) != r || r.Socials.Length == 0) kind = false;
      if (r.Tone != MoveTone.Heat && (Adult(r.Gives) || Adult(r.Hurts) || r.Gives == Emotion.Flirty)) safe = false;
      if (r.Tone == MoveTone.Comfort && Adult(r.Mood)) safe = false;
    }
    Ok(enough, "interactions : au moins deux de plus pour chacune des 26 emotions, la premiere des le niveau 1");
    Ok(kind, "interactions : numeros uniques, avec un geste du jeu");
    Ok(safe, "interactions : rien d'adulte ni de seducteur hors du ton romantique");
    Ok(MoveRules.Chance(MoveTone.Share, 50, Emotion.Happy, 0) > MoveRules.Chance(MoveTone.Share, 50, Emotion.Angry, 0) && MoveRules.Chance(MoveTone.Open, 80, Emotion.Fine, 0) > MoveRules.Chance(MoveTone.Open, -20, Emotion.Fine, 0)
      && MoveRules.Chance(MoveTone.Tease, -100, Emotion.Angry, -50) == 10f, "interactions : l'humeur de l'autre et la relation comptent");
    string wrong = "";
    foreach (MoveRule r in MoveRules.All) {
      MoveMenu m = MoveRules.MenuOf(r);
      if ((r.Tone == MoveTone.Heat) != (m == MoveMenu.Romantic) || r.Mood == Emotion.Angry && r.Tone != MoveTone.Comfort && m != MoveMenu.Mean
        || (r.Tone == MoveTone.Comfort || r.Id == MoveRules.Pardon) && m != MoveMenu.Friendly) wrong += " " + r.Id;
    }
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      if (e == Emotion.Fine) continue;
      MoveRule basic = new MoveRule(); basic.Id = (int)e; basic.Mood = e;
      if ((MoveRules.MenuOf(basic) == MoveMenu.Romantic) != (e == Emotion.Flirty || Adult(e) && e != Emotion.Jealous)) wrong += " " + e;
    }
    Ok(wrong == "" && MoveRules.MenuOf(MoveRules.Of(44)) == MoveMenu.Funny && MoveRules.MenuOf(MoveRules.Of(66)) == MoveMenu.Mean, "interactions : rangees dans la bonne categorie du jeu" + wrong);
    bool innocent = true;
    foreach (TeenRule r in ActionRules.Teens) { if (Adult(r.Gives) || r.Gives == Emotion.Flirty) innocent = false; foreach (Emotion e in r.Moods) if (Adult(e)) innocent = false; }
    Ok(MoveRules.All.TrueForAll(delegate(MoveRule r) { return r.Id < 100; }) && MoveRules.Of(MoveRules.Pardon).Mood == Emotion.Guilty, "interactions : numeros sous 100, le pardon part de la culpabilite");
    Ok(innocent, "ados : aucune action liee a une emotion d'adulte");

    // Activites en solo de l'humeur.
    bool some = true, sound = true, risky = true, modest = true; var seen = new HashSet<int>();
    foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      if (e == Emotion.Fine) continue;
      var mine = AloneRules.For(e, 3); int own = 0;
      foreach (AloneRule r in mine) if (r.Gives == e) own++;
      if (mine.Count == 0 || own > 1) some = false;
    }
    foreach (AloneRule r in AloneRules.All) {
      if (!seen.Add(r.Id) || AloneRules.Of(r.Id) != r || r.Gestures.Length < 2 || r.Gives == Emotion.Fine && r.Calm >= 1f) sound = false;
      if (r.Hurts == Emotion.Fine || !r.Shy && (r.Risk <= 0 || r.Risk >= 50) || r.Shy && r.Risk != 0) risky = false;
      if (Adult(r.Gives) || Adult(r.Hurts) || r.Gives == Emotion.Flirty) modest = false;
    }
    Ok(some, "solo : chaque emotion a au moins une activite, et une seule au plus la prolonge");
    Ok(sound, "solo : numeros uniques, avec des gestes et un effet");
    Ok(risky, "solo : toujours un risque, jamais plus probable que la reussite");
    Ok(modest, "solo : aucune activite ne donne une emotion d'adulte");
    Ok(AloneRules.Of(5).GoesWrong(true, 99f) && !AloneRules.Of(5).GoesWrong(false, 0f) && AloneRules.Of(3).GoesWrong(false, 29f) && !AloneRules.Of(3).GoesWrong(true, 30f), "solo : temoin ou hasard, selon l'activite");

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

    // Animaux
    Func<Emotion, int, float, PetNature, float> come = PetRules.ComfortChance;
    Ok(come(Emotion.Sad, 2, 50, 0) > 0 && come(Emotion.Lonely, 3, 50, 0) > come(Emotion.Lonely, 2, 50, 0) && come(Emotion.Sad, 2, 90, 0) > come(Emotion.Sad, 2, 50, 0), "animal : console plus souvent un Sim tres triste, ou tres aime");
    Ok(come(Emotion.Sad, 1, 100, PetNature.Warm) == 0 && come(Emotion.Sad, 3, 19, PetNature.Warm) == 0 && come(Emotion.Angry, 3, 100, PetNature.Warm) == 0 && come(Emotion.Happy, 3, 100, PetNature.Warm) == 0, "animal : ni pour une petite tristesse, ni pour un inconnu, ni pour un Sim en colere ou joyeux");
    Ok(come(Emotion.Sad, 3, 50, PetNature.Warm) > come(Emotion.Sad, 3, 50, 0) && come(Emotion.Sad, 3, 50, PetNature.Distant) < come(Emotion.Sad, 3, 50, 0) && come(Emotion.Sad, 3, 100, PetNature.Warm) < 50, "animal : le caractere compte");
    Ok(PetRules.FrightChance(60, PetNature.Timid) == 95f && PetRules.FrightChance(60, 0) == 60f && PetRules.FrightChance(60, PetNature.Bold) == 30f, "animal : un craintif a peur plus facilement qu'un hardi");
    Ok(PetRules.Fright(60, 0, 59) == PetFright.Hide && PetRules.Fright(60, 0, 60) == PetFright.None && PetRules.Fright(60, PetNature.Bold, 10) == PetFright.Stand && PetRules.Fright(60, PetNature.Bold | PetNature.Timid, 10) == PetFright.Hide, "animal : se cache, fait face ou ne reagit pas");

    ActionKind g;
    Ok(ActionRules.FromSocial("Friendly Hug", out g) && g == ActionKind.Hug && ActionRules.FromSocial("Tell Joke", out g) && g == ActionKind.Joke && !ActionRules.FromSocial("Chat", out g) && !ActionRules.FromSocial("", out g), "gestes reconnus");
    return fail;
  }
}
