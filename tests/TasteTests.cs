using System;
using System.Collections.Generic;
using EmotionsTS3;
static class TasteTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static int Main() {
    bool good = true; var likes = new HashSet<int>(); var offs = new HashSet<int>(); int four = 0, two = 0, n0 = 4000;
    for (ulong i = 1; i <= (ulong)n0; i++) {
      int[] t = TasteRules.Draw(i), again = TasteRules.Draw(i); var seen = new HashSet<int>();
      if (t.Length != TasteRules.Slots) good = false;
      for (int k = 0; k < t.Length; k++) {
        if (t[k] != again[k] || t[k] >= TasteRules.Count || t[k] >= 0 && !seen.Add(t[k])) good = false;
        if (t[k] < 0) { if (k != 3 && k != 5) good = false; continue; }
        if (TasteRules.IsLook(t[k]) != (k == 0 || k == 2)) good = false;
        if (k < TasteRules.Likes) likes.Add(t[k]); else offs.Add(t[k]);
      }
      if (t[3] >= 0) four++; if (t[5] >= 0) two++;
    }
    Ok(good, "tirage : stable, gouts tous differents, et ce qui refroidit n'est jamais physique");
    Ok(likes.Count == 25 && offs.Count == 15, "tirage : tout peut sortir (" + likes.Count + " attirances, " + offs.Count + " repulsions)");
    Ok(Math.Abs(four * 2 - n0) < n0 / 10 && Math.Abs(two * 2 - n0) < n0 / 10, "tirage : une quatrieme attirance et une deuxieme repulsion une fois sur deux (" + four + ", " + two + " sur " + n0 + ")");
    // Les trois gouts de la 0.12.1, calcules ici comme alors.
    int[] L = { 0, 1, 2, 13, 14, 15, 16, 19, 20, 21, 25 }, I = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 29, 30, 31, 34 }, T = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 30, 33, 34, 36, 37 };
    bool kept = true; for (ulong i = 1; i < 3000; i++) { int a = L[EmotionResolver.Mix(i, 1) % 11], b = I[EmotionResolver.Mix(i, 2) % 14], c; uint m = EmotionResolver.Mix(i, 3); do c = T[m++ % 15]; while (c == b); int[] t = TasteRules.Draw(i); if (t[0] != a || t[1] != b || t[4] != c) kept = false; }
    Ok(kept, "tirage : les trois gouts d'avant ne changent pas");
    // Part des Sims qui attirent (60 et plus), avant et maintenant, si un critere sur quatre correspond.
    var rnd = new Random(1); int before = 0, now = 0, tries = 40000;
    for (int i = 0; i < tries; i++) { float ch = (float)rnd.NextDouble(); int l = 0, o = 0; for (int k = 0; k < 2; k++) if (rnd.Next(4) == 0) l++; if (rnd.Next(4) == 0) o++;
      if (20 + 30 * ch + 20 * l - 25 * o + 6 >= 60) before++;
      l = o = 0; for (int k = 3 + rnd.Next(2); k > 0; k--) if (rnd.Next(4) == 0) l++; for (int k = 1 + rnd.Next(2); k > 0; k--) if (rnd.Next(4) == 0) o++;
      if (EmotionResolver.Attraction(ch, false, l, o, 40, false) >= 60) now++; }
    Ok(Math.Abs(now - before) < tries * 0.03, "equilibre : " + 100 * now / tries + " % des Sims attirent, contre " + 100 * before / tries + " % avec deux et une");
    bool grows = true; for (int k = 1; k < 5; k++) if (EmotionResolver.Attraction(0.5f, false, k, 0, 0, false) <= EmotionResolver.Attraction(0.5f, false, k - 1, 0, 0, false)) grows = false;
    Ok(grows && EmotionResolver.Attraction(0.5f, false, 1, 1, 0, false) < EmotionResolver.Attraction(0.5f, false, 0, 0, 0, false), "chaque attirance ajoute, et une repulsion pese plus qu'une attirance");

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
    Ok(once && placed == TasteRules.Count && most <= 9 && TasteRules.GroupOf(-1) == -1, "categories : chaque critere une seule fois, et la grille suffit");
    Ok(TasteRules.AskChance(-100) == 25 && TasteRules.AskChance(100) == 95 && TasteRules.Shares(60) && !TasteRules.Shares(30), "reponses");
    // Attirances d'autres mods.
    int va = TasteRules.IdOf("Exemple_Nuit_Vampires"), vb = TasteRules.IdOf("B_2"), vo = TasteRules.IdOf("B_3");
    Ok(va == 1498921357 && TasteRules.IdOf("exemple_NUIT_vampires") == va && TasteRules.IsCustom(va) && va + 1 > 0 && !TasteRules.IsCustom(37) && !TasteRules.IsCustom(-1), "attirance ajoutee : numero stable, il est dans les sauvegardes (" + va + ")");
    bool keep = true, calm = true; int filled = 0, cooled = 0, moved = 0;
    for (ulong i = 1; i <= (ulong)n0; i++) {
      int[] old = TasteRules.Draw(i), t = TasteRules.Draw(i), u = TasteRules.Draw(i), same0 = TasteRules.Draw(i);
      TasteRules.Fill(t, i, new[] { va }, new[] { vo }); TasteRules.Fill(u, i, new[] { va, vb }, new[] { vo }); TasteRules.Fill(same0, i, new int[0], new int[0]);
      for (int k = 0; k < 6; k++) { if (old[k] >= 0 && t[k] != old[k] || old[k] != same0[k]) keep = false; if (t[k] != old[k] && k != 3 && k != 5) keep = false; }
      if (t[3] == va) filled++; if (t[5] == vo) cooled++; if (u[3] != t[3]) { moved++; if (u[3] != vb) calm = false; }
    }
    Ok(keep && filled > n0 / 5 && filled < n0 * 3 / 10 && cooled > n0 / 5 && cooled < n0 * 3 / 10, "attirances ajoutees : seulement dans une case vide, pour un Sim sur quatre (" + filled + ", " + cooled + " sur " + n0 + ")");
    Ok(calm && moved > filled / 3 && moved < filled * 2 / 3, "un mod de plus : les autres Sims gardent leur tirage (" + moved + " changent)");
    bool names = Enum.GetValues(typeof(TasteName)).Length == TasteRules.Count; for (int i = 0; i < TasteRules.Count; i++) if (TasteRules.Find(((TasteName)i).ToString().ToLower()) != i) names = false;
    Ok(names && (int)TasteName.BlondHair == TasteRules.Hair && (int)TasteName.BlueEyes == TasteRules.Eyes && (int)TasteName.Beard == TasteRules.Beard && (int)TasteName.FormalWear == TasteRules.Dressy && (int)TasteName.Grumpy == 37 && TasteRules.Find("Rien") == -1, "noms publics des attirances du mod");
    return fail;
  }
}
