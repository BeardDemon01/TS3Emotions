using System;
using System.Collections.Generic;
using EmotionsTS3;
static class T {
  static int fail; static ResolverSettings S = new ResolverSettings();
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static List<Contribution> L(params object[] a) { var l = new List<Contribution>(); for (int i = 0; i < a.Length; i += 3) l.Add(new Contribution(a[i].ToString(), (Emotion)a[i], Convert.ToSingle(a[i+1]), (bool)a[i+2])); return l; }
  static EmotionResult R(List<Contribution> l, Emotion p, float ps, float h) { return EmotionResolver.Resolve(l, p, ps, h, S); }
  // Minutes de jeu pour redevenir joyeux apres une faim extreme, avec une mise a jour toutes les 10 minutes.
  static int Recovery(Pace p) {
    var s = new ResolverSettings(); s.Apply(p); var well = L(Emotion.Happy,2,false); Emotion e = Emotion.Uncomfortable; float score = 6; int m = 0;
    while (e != Emotion.Happy && m < 6000) { var r = EmotionResolver.Resolve(well, e, score, 1f/6, s); e = r.Primary; score = r.Score; m += 10; }
    return m;
  }
  static int Main() {
    Ok(R(L(), Emotion.Fine, 0, 0).Primary == Emotion.Fine, "rien : serein");
    var r = R(L(Emotion.Happy,1,true, Emotion.Happy,1,true, Emotion.Happy,1,true, Emotion.Happy,3,true, Emotion.Happy,3,true), Emotion.Fine, 0, 0);
    Ok(r.Primary == Emotion.Fine && r.Level == 0, "le confort seul laisse serein");
    r = R(L(Emotion.Happy,1,true, Emotion.Happy,1,true, Emotion.Happy,2.5,false), Emotion.Fine, 0, 0);
    Ok(r.Primary == Emotion.Happy && r.Level == 2, "le confort renforce une vraie joie");
    var calm = L(Emotion.Sad,6,false); EmotionResolver.Calm(calm, Emotion.Sad, 0.4f, S);
    Ok(R(calm, Emotion.Sad, 2.4f, 1f/6).Level == 2, "apaiser un deuil : un seul niveau de moins tant que la cause est la");
    calm.AddRange(L(Emotion.Confident,2.5,false, Emotion.Confident,1.8,false));
    Ok(R(calm, Emotion.Sad, 2.4f, 1f/6).Primary == Emotion.Sad, "une bonne journee et un compliment n'effacent pas un deuil apaise");
    calm = L(Emotion.Sad,3,false, Emotion.Sad,2,false); EmotionResolver.Calm(calm, Emotion.Sad, 0.3f, S); Ok(R(calm, Emotion.Fine, 0, 0).Level == 1, "niveau 2 : il en reste au moins 1, meme avec plusieurs causes");
    calm = L(Emotion.Tense,1.5,false); EmotionResolver.Calm(calm, Emotion.Tense, 0.6f, S); Ok(R(calm, Emotion.Fine, 0, 0).Level == 0, "une petite tension disparait avec une douche");
    calm = L(); EmotionResolver.Calm(calm, Emotion.Sad, 0.4f, S); Ok(R(calm, Emotion.Sad, 2.4f, 1.5f).Level == 1, "cause disparue : l'apaisement garde tout son effet");
    r = R(L(Emotion.Happy,3,true, Emotion.Sad,6,false), Emotion.Fine, 0, 0);
    Ok(r.Primary == Emotion.Sad && r.Level == 3, "un beau decor n'efface pas un deuil");
    r = R(L(Emotion.Sad,3,false, Emotion.Angry,3.2,false), Emotion.Sad, 3, 0.1f);
    Ok(r.Primary == Emotion.Sad && r.Secondary == Emotion.Angry, "pas de bascule pour un petit ecart, sentiment mele");
    Ok(R(L(Emotion.Sad,3,false, Emotion.Angry,4,false), Emotion.Sad, 3, 0.1f).Primary == Emotion.Angry, "bascule si nettement plus fort");
    r = R(L(), Emotion.Angry, 6, 1.5f); Ok(r.Primary == Emotion.Angry && r.Level == 2 && r.Lingering, "la colere retombe peu a peu");
    Ok(R(L(), Emotion.Angry, 6, 6f).Primary == Emotion.Fine, "puis disparait");
    float sc = 6; Emotion e = Emotion.Angry; int n = 0; while (e != Emotion.Fine && n < 1000) { r = R(L(), e, sc, 1f/6); sc = r.Score; e = r.Primary; n++; }
    Ok(n > 20 && n < 30, "meme retombee avec des mises a jour de 10 min (" + n + " pas)");
    var pace = new ResolverSettings(); pace.Apply(Pace.Normal);
    Ok(pace.HalfLifeHours == S.HalfLifeHours && pace.SwitchMargin == S.SwitchMargin && (int)Pace.Normal == 0, "rythme normal : rien ne change");
    int slow = Recovery(Pace.Slow), normal = Recovery(Pace.Normal), fast = Recovery(Pace.Fast), now = Recovery(Pace.Immediate);
    Ok(normal == 210 && slow == 420 && fast == 70 && now == 10, "retour a la joie apres une faim extreme : lent " + slow + " min, normal " + normal + ", rapide " + fast + ", immediat " + now);
    pace.Apply(Pace.Immediate);
    r = EmotionResolver.Resolve(L(), Emotion.Angry, 6, 0, pace); Ok(r.Primary == Emotion.Fine && r.Level == 0 && !r.Lingering, "immediat : plus de cause, plus d'emotion");
    r = EmotionResolver.Resolve(L(Emotion.Sad,3,false, Emotion.Angry,3,false), Emotion.Angry, 3, 1f/6, pace); Ok(r.Primary == Emotion.Angry, "immediat : a egalite, l'emotion en cours reste");
    Ok(R(L(Emotion.Happy,4,false, Emotion.Flirty,3,false), Emotion.Fine,0,0).Primary == Emotion.Flirty, "une emotion precise passe avant la joie");
    Ok(EmotionResolver.Habituation(8) < 0.4f, "accoutumance");
    Ok(EmotionResolver.MemoryStrength(10, 200) >= 3f && EmotionResolver.MemoryStrength(3, 21) < 0.5f, "souvenirs forts durables, petits oublies");
    Func<float,float> stays = f => { var ps = new ResolverSettings(); ps.Personal(f); Emotion x = Emotion.Angry; float q = 6; int k = 0; while (x != Emotion.Fine && k < 1000) { var v = EmotionResolver.Resolve(L(), x, q, 1f/6, ps); x = v.Primary; q = v.Score; k++; } return k / 6f; };
    float teen = stays(EmotionResolver.AgeLinger(false,true,false)), adult = stays(EmotionResolver.AgeLinger(false,false,false)), elder = stays(EmotionResolver.AgeLinger(false,false,true)), fiery = stays(1.6f);
    Ok(teen < adult && adult < elder && adult < fiery, "duree d'une fureur sans cause : ado " + teen.ToString("0.0") + " h, adulte " + adult.ToString("0.0") + ", tete brulee " + fiery.ToString("0.0") + ", aine " + elder.ToString("0.0"));
    var own = new ResolverSettings(); own.Apply(Pace.Immediate); own.Personal(2f); Ok(own.HalfLifeHours == 0 && own.SwitchMargin == 1f, "rythme immediat : pareil pour tous");
    own = new ResolverSettings(); own.Personal(99f); Ok(own.HalfLifeHours == S.HalfLifeHours * 2.5f, "traits cumules : duree bornee");
    Ok(EmotionResolver.Wear(Emotion.Sad,1) == 0 && EmotionResolver.Wear(Emotion.Sad,2) > 0 && EmotionResolver.Wear(Emotion.Sad,3) > EmotionResolver.Wear(Emotion.Sad,2) && EmotionResolver.Wear(Emotion.Happy,3) == 0 && EmotionResolver.Wear(Emotion.Bored,3) == 0 && EmotionResolver.NeedLoss(1) == 0, "consequences : seulement des le niveau 2");
    // Emotions ajoutees par d'autres mods
    var c = new CustomEmotion { Key = "Test_Nostalgique", Like = Emotion.Sad, Names = CustomEmotion.ParseNames("a|b|c") };
    Ok(Emotions.Register(c) == null && Emotions.Known(c.Id) == c.Id && Emotions.Base(c.Id) == Emotion.Sad && !Emotions.IsAdult(c.Id), "emotion ajoutee : reconnue, sur le modele de la tristesse");
    Ok((int)c.Id == 0x40000000 + 857767404, "son numero ne change jamais : il est dans les sauvegardes (" + ((int)c.Id - 0x40000000) + ")");
    Ok(Emotions.IdOf("test_NOSTALGIQUE", Emotion.Sad) == c.Id && Emotions.IdOf("Test_Nostalgie", Emotion.Sad) != c.Id, "numero : tire du nom, sans tenir compte des majuscules");
    r = EmotionResolver.Resolve(new List<Contribution> { new Contribution("x", c.Id, 6, false), new Contribution("y", Emotion.Sad, 4, false) }, Emotion.Fine, 0, 0, S);
    Ok(r.Primary == c.Id && r.Level == 3 && r.Secondary == Emotion.Sad && r.Cause == "x", "calcul : distincte de son modele, et melangeable avec lui");
    r = EmotionResolver.Resolve(L(), c.Id, 6, 1.5f, S); Ok(r.Primary == c.Id && r.Lingering, "calcul : elle retombe peu a peu");
    Ok(EmotionResolver.Caught(c.Id) == c.Id && EmotionResolver.ContagionWeight(c.Id, 3, 80) == EmotionResolver.ContagionWeight(Emotion.Sad, 3, 80) && EmotionResolver.WorkFactor(c.Id) == -2f, "elle se comporte comme son modele");
    var hot = new CustomEmotion { Key = "Test_Passion", Like = Emotion.Desire, Names = c.Names };
    Ok(Emotions.Register(hot) == null && Emotions.IsAdult(hot.Id) && EmotionResolver.Public(hot.Id) == Emotion.Flirty, "modele d'adulte : jamais chez les plus jeunes");
    Ok(EmotionResolver.Young(hot.Id, true) == Emotion.Happy && EmotionResolver.Young(Emotion.InLove, true) == Emotion.Happy && EmotionResolver.Young(Emotion.Flirty, true) == Emotion.Happy
      && EmotionResolver.Young(Emotion.Desire, false) == Emotion.Flirty && EmotionResolver.Young(Emotion.Jealous, true) == Emotion.Angry && EmotionResolver.Young(Emotion.Craving, true) == Emotion.Fine, "enfant : jamais seducteur ; ado : version tout public");
    bool safe = true; for (int i = 0; i < 200; i++) safe &= (int)EmotionResolver.Guess(c.Id, 0.1f, (ulong)i, 2, 3) >= 0; Ok(safe, "deviner une emotion ajoutee");
    Ok(Emotions.Register(new CustomEmotion { Key = "TEST_nostalgique", Like = Emotion.Happy, Names = c.Names }) != null, "nom deja pris : refuse");
    Ok(Emotions.Register(new CustomEmotion { Key = "SansPseudo", Like = Emotion.Sad, Names = c.Names }) != null && Emotions.Register(new CustomEmotion { Key = "A_b", Like = Emotion.Fine, Names = c.Names }) != null && CustomEmotion.ParseNames("a|b") == null && CustomEmotion.ParseNames("a||c") == null, "descriptions incompletes refusees");
    Emotions.Clear();
    Ok(Emotions.Known(c.Id) == Emotion.Sad && Emotions.Known(hot.Id) == Emotion.Desire && Emotions.IsAdult(hot.Id), "mod retire : on revient au modele");
    r = EmotionResolver.Resolve(L(), c.Id, 6, 1.5f, S); Ok(r.Primary == Emotion.Sad && r.Level == 2 && r.Lingering, "mod retire : l'emotion en cours continue sous la forme de son modele");
    Ok(Emotions.Known((Emotion)500) == Emotion.Fine && Emotions.Known((Emotion)(-3)) == Emotion.Fine && Emotions.Known((Emotion)0x7FFFFFFF) == Emotion.Fine, "numero incomprehensible : serein");
    bool same = true; for (int i = 0; i < EmotionResolver.Count; i++) same &= (int)Emotions.Known((Emotion)i) == i && Emotions.SlotOf((Emotion)i) == i; Ok(same, "les 27 emotions gardent leur numero");
    bool open = true; for (int i = 21; i < EmotionResolver.Count; i++) open &= !Emotions.IsAdult((Emotion)i) && EmotionResolver.Public((Emotion)i) == (Emotion)i && EmotionResolver.Young((Emotion)i, true) == (Emotion)i;
    Ok(open && Emotions.IsAdult(Emotion.Desire) && Emotions.IsAdult(Emotion.Fulfilled) && !Emotions.IsAdult(Emotion.Uncomfortable), "nouvelles emotions : pour tous les ages, sans ouvrir celles des adultes");
    Ok(EmotionResolver.Count <= 32, "le numero des emotions ajoutees garde 5 bits pour le modele");
    Ok(EmotionResolver.ReliefWeight(Emotion.Scared, 1) == 0 && EmotionResolver.ReliefWeight(Emotion.Scared, 3) > EmotionResolver.ReliefWeight(Emotion.Scared, 2) && EmotionResolver.ReliefWeight(Emotion.Uncomfortable, 2) == 0 && EmotionResolver.ReliefWeight(Emotion.Sad, 3) == 0, "soulagement : apres une forte peur, pas apres un chagrin");
    Ok(EmotionResolver.Aged(Emotion.Happy, false, 12, false) == Emotion.Nostalgic && EmotionResolver.Aged(Emotion.Happy, false, 7, false) == Emotion.Happy && EmotionResolver.Aged(Emotion.Happy, false, 7, true) == Emotion.Nostalgic
      && EmotionResolver.Aged(Emotion.Angry, true, 50, true) == Emotion.Angry && EmotionResolver.Aged(Emotion.InLove, false, 50, true) == Emotion.InLove, "nostalgie : bons souvenirs anciens seulement, plus tot chez un aine");
    // Meteo et saisons
    Func<Sky,int,float,float> wet = (sky, h, from) => { for (int i = 0; i < h * 6; i++) from = ClimateRules.Wet(from, 1f/6, sky, 6); return from; };
    Ok(ClimateRules.RainWeight(wet(Sky.Rain,5,0), 6) == 0 && ClimateRules.RainWeight(wet(Sky.Rain,7,0), 6) > 0, "pluie : une averse de 5 h ne pese pas, 7 h si");
    float storm = ClimateRules.RainWeight(wet(Sky.Rain,100,0), 6);
    Ok(R(L(Emotion.Sad,ClimateRules.RainWeight(10, 6),false), Emotion.Fine,0,0).Level == 0 && R(L(Emotion.Sad,storm*1.3f*1.3f,false), Emotion.Fine,0,0).Level == 1, "pluie : d'abord rien de visible, puis le niveau 1 au plus, meme chez un hypersensible");
    Ok(ClimateRules.RainWeight(wet(Sky.Clear,7,18), 6) == 0 && ClimateRules.RainWeight(13, 6) >= 1, "pluie : visible apres 13 h, oubliee apres 7 h sans pluie");
    Ok(R(L(Emotion.Sad,storm,false, Emotion.Happy,3,false), Emotion.Fine,0,0).Primary == Emotion.Happy, "pluie : elle n'efface pas une vraie joie");
    Ok(ClimateRules.SnowWeight(-5) == 0 && ClimateRules.SnowWeight(0) >= 1 && ClimateRules.SnowWeight(8) >= 1 && ClimateRules.SnowWeight(15) < 1 && ClimateRules.SnowWeight(16) == 0, "premiere neige : encore la au reveil, finie le lendemain");
    Ok(R(L(Emotion.Happy,ClimateRules.NightWeight,false), Emotion.Fine,0,0).Level == 1 && R(L(Emotion.Happy,ClimateRules.NightWeight*1.4f*1.2f,false, Emotion.Happy,3,true), Emotion.Fine,0,0).Level == 1, "nuit d'ete : niveau 1, meme avec du confort");
    Ok(ClimateRules.SnowEmotion(true,false,false) == Emotion.Playful && ClimateRules.SnowEmotion(false,false,true) == Emotion.Nostalgic && ClimateRules.RainEmotion(true) == Emotion.Bored, "meteo : chaque age la vit a sa facon");
    return fail;
  }
}
