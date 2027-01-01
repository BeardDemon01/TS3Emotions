using System;
using System.Collections.Generic;
using EmotionsTS3;
static class FeudTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }

  // Jour ou la rivalite commence, avec une dispute tous les tant de jours ; 0 = jamais en 60 jours.
  static int Starts(int every) {
    float clashes = 0, worth = 0;
    for (int day = 1; day <= 60; day++) {
      if (day % every == 0) clashes = FeudRules.Count(clashes, 1, 24 * every, ref worth);
      if (FeudRules.Starts(clashes, 8, 0)) return day;
      clashes = FeudRules.Fade(clashes);
    }
    return 0;
  }

  static int Main() {
    var ids = new HashSet<int>(); bool sound = true;
    foreach (FeudRule r in FeudRules.All) if (!ids.Add(r.Id) || FeudRules.Of(r.Id) != r || r.Socials.Length == 0 || r.When == FeudStage.None || r.Ease <= 0 || r.Ease > 1 || (r.Menu == MoveMenu.Mean) != (r.Id == FeudRules.Taunt)) sound = false;
    Ok(sound && ids.Count == 5, "cinq gestes, numeros uniques, seule la provocation est dans Mechant");
    Ok((int)FeudStage.Rival == 1 && (int)FeudStage.Truce == 2, "valeurs des sauvegardes");

    float w = 0, c = FeudRules.Count(0, 1, 1000, ref w);
    for (int i = 0; i < 10; i++) c = FeudRules.Count(c, 1, 0.1f, ref w);
    Ok(c == 1, "dix piques de suite : une seule dispute");
    c = FeudRules.Count(c, 2, 0.5f, ref w); Ok(c == 2, "une dispute qui finit en bagarre compte comme une bagarre");
    c = FeudRules.Count(c, 2, 0.5f, ref w); Ok(c == 2, "la bagarre, annoncee aux deux Sims, compte une fois");
    c = FeudRules.Count(c, 2, 24, ref w); Ok(c == 4 && FeudRules.Starts(c, 10, -20), "deux bagarres : rivaux");
    Ok(!FeudRules.Starts(c, 10, 60) && !FeudRules.Starts(c, 2, -20), "ni entre bons amis, ni quand les souvenirs sont apaises");
    int daily = Starts(1); Ok(daily > 3 && daily < 9, "une dispute par jour : rivaux au jour " + daily);
    Ok(Starts(3) == 0, "une dispute tous les trois jours : jamais rivaux");
    c = 1; int days = 0; while (c > 0 && days < 99) { c = FeudRules.Fade(c); days++; } Ok(days < 8, "une dispute isolee s'oublie en " + days + " jours");

    var v = new FeudView { Liking = -60, Grudge = 12 }; Func<int, float> chance = id => FeudRules.Chance(FeudRules.Of(id), v);
    float raw = chance(FeudRules.Offer); Ok(raw > 10 && raw < 40, "a chaud, la treve est difficile : " + raw);
    Ok(chance(FeudRules.Gift) > raw && chance(FeudRules.Bury) > chance(FeudRules.Gift), "le cadeau aide, et la paix est plus facile pendant la treve");
    v.QuietDays = 5; Ok(chance(FeudRules.Offer) > raw, "attendre aide"); v.Eased = 20; float eased = chance(FeudRules.Offer); v.Broken = 2; Ok(chance(FeudRules.Offer) < eased, "une treve rompue se paie");
    v.Mood = Emotion.Angry; float mad = chance(FeudRules.Offer); v.Mood = Emotion.Happy; Ok(chance(FeudRules.Offer) > mad + 30, "son humeur compte");
    v = new FeudView { Liking = -100, Grudge = 99, Broken = 3, Nature = -15, Mood = Emotion.Angry }; Ok(chance(FeudRules.Offer) == 5, "jamais impossible");
    Ok(-80 + FeudRules.PeaceLiking(-80) < 0 && -80 + FeudRules.PeaceLiking(-80) > -40 && FeudRules.PeaceLiking(30) == 10, "la paix releve la relation, sans en faire une amitie");
    Console.WriteLine(fail == 0 ? "TOUT EST BON" : fail + " ECHEC(S)");
    return fail;
  }
}
