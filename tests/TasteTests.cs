using System;
using System.Collections.Generic;
using EmotionsTS3;
static class TasteTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static int Main() {
    bool good = true; var likes = new HashSet<int>(); var offs = new HashSet<int>();
    for (ulong i = 1; i < 5000; i++) {
      int a, b, c, a2, b2, c2; TasteRules.Draw(i, out a, out b, out c); TasteRules.Draw(i, out a2, out b2, out c2);
      if (a != a2 || b != b2 || c != c2 || a == b || c == a || c == b || !TasteRules.IsLook(a) || TasteRules.IsLook(b) || TasteRules.IsLook(c) || Math.Max(a, Math.Max(b, c)) >= TasteRules.Count) good = false;
      likes.Add(a); likes.Add(b); offs.Add(c);
    }
    Ok(good, "tirage : stable, trois gouts differents, et ce qui refroidit n'est jamais physique");
    Ok(likes.Count == 25 && offs.Count == 15, "tirage : tout peut sortir (" + likes.Count + " attirances, " + offs.Count + " repulsions)");

    int H = TasteRules.Hair, E = TasteRules.Eyes;
    Ok(TasteRules.HairOf(20, 18, 16) == H + 2 && TasteRules.HairOf(0, 0, 0) == H + 2, "cheveux noirs");
    Ok(TasteRules.HairOf(80, 52, 32) == H + 1 && TasteRules.HairOf(110, 75, 48) == H + 1, "cheveux bruns");
    Ok(TasteRules.HairOf(214, 178, 110) == H && TasteRules.HairOf(170, 130, 80) == H, "cheveux blonds");
    Ok(TasteRules.HairOf(165, 66, 30) == H + 3, "cheveux roux");
    Ok(TasteRules.HairOf(200, 200, 198) == H + 4 && TasteRules.HairOf(130, 130, 132) == H + 4, "cheveux gris et blancs");
    Ok(TasteRules.HairOf(40, 90, 200) == H + 5 && TasteRules.HairOf(230, 60, 160) == H + 5 && TasteRules.HairOf(50, 180, 70) == H + 5, "cheveux de couleur vive");
    Ok(TasteRules.EyesOf(70, 120, 180) == E && TasteRules.EyesOf(90, 130, 75) == E + 1 && TasteRules.EyesOf(95, 60, 30) == E + 2
      && TasteRules.EyesOf(130, 134, 138) == E + 3 && TasteRules.EyesOf(200, 20, 30) == E + 4 && TasteRules.EyesOf(20, 18, 17) == E + 2, "yeux bleus, verts, marron, gris, rouges, tres fonces");
    bool inRange = true; for (int r = 0; r < 256; r += 15) for (int g = 0; g < 256; g += 15) for (int b = 0; b < 256; b += 15) {
      int h = TasteRules.HairOf(r, g, b), e = TasteRules.EyesOf(r, g, b); if (h < H || h >= E || e < E || e >= TasteRules.Beard) inRange = false; }
    Ok(inRange, "toute couleur a un nom");

    Ok(TasteRules.Includes(Attracted.Men, true) && !TasteRules.Includes(Attracted.Men, false) && TasteRules.Includes(Attracted.Both, true) && TasteRules.Includes(Attracted.Both, false) && !TasteRules.Includes(Attracted.Nobody, true) && !TasteRules.Includes(Attracted.Nobody, false), "orientation : hommes, femmes, les deux, personne");
    // Sans choix du joueur : exactement la regle du jeu, pour deux Sims.
    bool same = true;
    foreach (int x in new[] { -1, 0, 2 }) foreach (int y in new[] { -1, 0, 2 }) foreach (bool ss in new[] { false, true }) foreach (bool ok in new[] { false, true }) {
      bool game = x > 0 && y > 0 || (!ss || ok) && x >= 0 && y >= 0;
      if (game != (TasteRules.GameWants(x, ss, ok) && TasteRules.GameWants(y, ss, ok))) same = false; }
    Ok(same, "orientation laissee au jeu : meme resultat que le jeu");
    Ok(!TasteRules.Desires(Attracted.Both, LoveStyle.Asexual) && TasteRules.FallsInLove(Attracted.Both, LoveStyle.Asexual) && TasteRules.Desires(Attracted.Men, LoveStyle.Aromantic) && !TasteRules.FallsInLove(Attracted.Men, LoveStyle.Aromantic) && !TasteRules.Desires(Attracted.Nobody, LoveStyle.Full) && !TasteRules.FallsInLove(Attracted.Nobody, LoveStyle.Full), "asexuel : l'amour sans desir ; aromantique : l'inverse ; personne : ni l'un ni l'autre");
    bool kind = true; foreach (Emotion e in Enum.GetValues(typeof(Emotion))) {
      if (TasteRules.Suit(e, true, true) != e) kind = false;
      Emotion n = TasteRules.Suit(e, false, false);
      if (n != e && n != Emotion.Happy && n != Emotion.Fine) kind = false; // jamais une emotion negative
    }
    Ok(kind && TasteRules.Suit(Emotion.Desire, false, true) == Emotion.Flirty && TasteRules.Suit(Emotion.InLove, true, false) == Emotion.Happy && TasteRules.Suit(Emotion.Craving, false, true) == Emotion.Fine, "une orientation ne donne jamais d'emotion negative");
    int placed = 0, most = 0; bool once = true; for (int i = 0; i < TasteRules.Count; i++) { int n = 0; foreach (int[] g in TasteRules.Groups) foreach (int x in g) if (x == i) n++; if (n != 1 || TasteRules.GroupOf(i) < 0) once = false; placed += n; }
    foreach (int[] g in TasteRules.Groups) most = Math.Max(most, g.Length);
    Ok(once && placed == TasteRules.Count && most <= 14 && TasteRules.GroupOf(-1) == -1, "categories : chaque critere une seule fois, et la grille suffit");
    Ok(TasteRules.AskChance(-100) == 25 && TasteRules.AskChance(100) == 95 && TasteRules.Shares(60) && !TasteRules.Shares(30), "reponses");
    return fail;
  }
}
