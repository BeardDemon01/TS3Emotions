// CasExtremes <taille> : des cas absurdes, pour voir ce qui devient lent, grossit sans fin ou se casse. Taille 1 pour les pull requests.
// Une ligne « MESURE nom millisecondes Ko_gardes octets_de_sauvegarde » par cas, lue par comparer.py.
// Ces durees sont celles du banc sous Mono : elles servent a comparer deux versions du mod, pas a predire le jeu.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization;
using Sims3.Gameplay.Actors; using Sims3.Gameplay.ActorSystems; using Sims3.Gameplay.CAS; using Sims3.Gameplay.Core; using Sims3.SimIFace; using Sims3.SimIFace.CAS; using EmotionsTS3;
static class CasExtremes {
  static Random R; static int Size;
  static void Case(string name, Action prepare, Action run, Action check) {
    R = new Random(7); Monde.New(); int memories = EmotionsTS3.Main.kMaxMemories, town = EmotionsTS3.Main.kMaxTownMemories;
    try {
      prepare(); long before = GC.GetTotalMemory(true); var w = Stopwatch.StartNew(); run(); w.Stop(); long kept = GC.GetTotalMemory(true) - before;
      Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "MESURE {0} {1:0.0} {2} {3}", name, w.Elapsed.TotalMilliseconds, Math.Max(0, kept / 1024), Save.Write().Length)); check();
    } catch (Exception e) { Monde.Ok(false, name + " : " + e); }
    EmotionsTS3.Main.kMaxMemories = memories; EmotionsTS3.Main.kMaxTownMemories = town;
  }
  static Sim Any() { return Monde.Sims[R.Next(Monde.Sims.Count)]; }
  static void Everyone() { foreach (var s in Monde.Sims) EmotionEngine.Update(s); }
  static void AllKnowEachOther() { for (int i = 0; i < Monde.Sims.Count; i++) for (int j = 0; j < i; j++) Monde.Know(Monde.Sims[i], Monde.Sims[j], R.Next(-100, 101)); }

  static int Main(string[] a) {
    Size = a.Length > 0 ? int.Parse(a[0]) : 1; Monde.Open();
    var moodlets = new List<BuffNames>(); var axes = new[] { MoodAxis.Happy, MoodAxis.Angry, MoodAxis.Stressed, MoodAxis.Uncomfortable }; for (int i = 0; i < 40; i++) moodlets.Add(Monde.Moodlet(i, (i % 2 == 0 ? 1 : -1) * (10 + i), axes[i % axes.Length]));
    { var heat = Monde.NewSim(null, CASAgeGenderFlags.Adult); EmotionEngine.Update(heat); } // la compilation a la volee ne compte pas dans le premier cas

    // Toute la ville dans la meme piece, chacun avec douze moodlets, et tout le monde se connait.
    Case("piece-bondee", () => { var lot = Monde.NewLot(7); for (int i = 0; i < 150 * Size; i++) { var s = Monde.NewSim(lot, CASAgeGenderFlags.Adult); for (int k = 0; k < 12; k++) s.BuffManager.AddElement(moodlets[(i * 5 + k * 3) % moodlets.Count], Origin.None); } AllKnowEachOther(); },
      () => { for (int n = 0; n < 3; n++) { Everyone(); Monde.Wait(0.2f); } },
      () => { int felt = 0; foreach (var s in Monde.Sims) { int shown = 0; foreach (var b in s.BuffManager.Buffs) if (b is EmotionBuffInstance) shown++; if (shown > 1) felt = -100000; if (shown == 1) felt++; } Monde.Ok(felt > 0, "piece bondee : au plus une emotion affichee par Sim (" + felt + " emus)"); });

    // Dix Sims furieux au milieu de centaines d'amis calmes : la colere ne doit pas faire le tour de la piece toute seule.
    Case("contagion", () => { var lot = Monde.NewLot(7); for (int i = 0; i < 150 * Size; i++) Monde.NewSim(lot, CASAgeGenderFlags.Child); for (int i = 0; i < Monde.Sims.Count; i++) for (int j = 0; j < i; j++) Monde.Know(Monde.Sims[i], Monde.Sims[j], 100f); },
      () => { for (int n = 0; n < 6; n++) { for (int i = 0; i < 10; i++) Store.Get(Monde.Sims[i].SimDescription.SimDescriptionId).BurstUntil = EmotionEngine.Now() + 1f; Everyone(); Monde.Wait(0.2f); } },
      () => { int first = Store.Get(Monde.Sims[0].SimDescription.SimDescriptionId).Level, worst = 0; for (int i = 10; i < Monde.Sims.Count; i++) worst = Math.Max(worst, Store.Get(Monde.Sims[i].SimDescription.SimDescriptionId).Level); Monde.Ok(first == 3 && worst < 2, "contagion : les sources sont au niveau " + first + ", les autres au plus au niveau " + worst); });

    // Une famille de plusieurs generations, toutes liees, ou chacun se marie, a des enfants et se fait trahir.
    Case("famille-enorme", () => { var lot = Monde.NewLot(7); int wide = 20 * Size; for (int i = 0; i < 6 * wide; i++) { var s = Monde.NewSim(lot, CASAgeGenderFlags.Adult); if (i >= wide) for (int p = 0; p < 2; p++) Monde.Parent(Monde.Sims[(i / wide - 1) * wide + (i + p) % wide % 2], s); } AllKnowEachOther(); },
      () => { foreach (var s in new List<Sim>(Monde.Sims)) { var o = Any(); if (o == s) continue; Memories.Add(s, MemoryKind.Marriage, o.SimDescription.SimDescriptionId, o.FirstName); Memories.TellFamily(s, MemoryKind.FamilyMarriage); Memories.TellFamily(s, MemoryKind.FamilyBirth); Memories.SpreadGrudge(s, o); Rumors.Witnessed(o, s, RumorKind.Betrayal, 9f); } Everyone(); },
      () => { int most = 0, news = 0; foreach (var s in Monde.Sims) { var l = Store.Get(s.SimDescription.SimDescriptionId).Memories; most = Math.Max(most, l.Count); news += l.FindAll(m => m.Kind == (int)MemoryKind.FamilyMarriage).Count; } Monde.Ok(most <= EmotionsTS3.Main.kMaxTownMemories && news > 0, "famille enorme : " + most + " souvenirs au plus par Sim"); });

    // Un joueur a regle le plafond des souvenirs sur un nombre enorme, puis le remet a 20.
    Case("milliers-de-souvenirs", () => { EmotionsTS3.Main.kMaxMemories = EmotionsTS3.Main.kMaxTownMemories = 1000000; var lot = Monde.NewLot(7); for (int i = 0; i < 30; i++) Monde.NewSim(lot, CASAgeGenderFlags.Adult); var st = Store.Get(Monde.Sims[0].SimDescription.SimDescriptionId);
        for (int i = 0; i < 3000 * Size; i++) { var m = new MemoryEntry(); m.Kind = (int)MemoryKind.Marriage; m.OtherId = Monde.Sims[i % 30].SimDescription.SimDescriptionId; m.OtherName = "x"; m.Emotion = (int)Emotion.Happy; m.Strength = 5f + i % 5; m.Hour = 90f - i % 80; st.Memories.Add(m); } },
      () => { var s = Monde.Sims[0]; var st = Store.Get(s.SimDescription.SimDescriptionId); for (int i = 0; i < 10; i++) { EmotionEngine.Update(s); Monde.Wait(0.2f); } Memories.Journal(st); EmotionsTS3.Main.kMaxMemories = 20; Memories.Prune(st, EmotionEngine.Now()); },
      () => Monde.Ok(Store.Get(Monde.Sims[0].SimDescription.SimDescriptionId).Memories.Count == 20, "milliers de souvenirs : revenus a 20"));

    // Des annees de jeu d'affilee avec des evenements tous les jours : la sauvegarde doit cesser de grossir.
    int half = 0; int days = 336 * Size;
    Case("annees-de-jeu", () => { var lot = Monde.NewLot(7); for (int i = 0; i < 12; i++) Monde.NewSim(lot, i % 5 == 0 ? CASAgeGenderFlags.Teen : CASAgeGenderFlags.Adult); AllKnowEachOther(); },
      () => { for (int d = 0; d < days; d++) { if (d == days / 2) half = Save.Write().Length;
          for (int n = 0; n < 8; n++) { Sim s = Any(), o = Any(); if (s == o) continue; ulong id = o.SimDescription.SimDescriptionId; Memories.Add(s, (MemoryKind)R.Next(0, 7), id, o.FirstName); Rumors.Witnessed(o, s, (RumorKind)R.Next(0, 4), 3f + R.Next(7)); Rumors.Tell(s, o); EmotionEngine.NoteExposure(s, (ulong)moodlets[R.Next(40)]); Timeline.Add(s, "LifeAge", "a" + d); Feelings.Add(Store.Get(s.SimDescription.SimDescriptionId), (Emotion)R.Next(1, 15), 4f, 20f, "f" + d + n); HomeMood.Change(s, R.Next(-20, 21)); }
          for (int t = 0; t < 3; t++) { Everyone(); Monde.Wait(8f); } EmotionEngine.DailyDecay(); } },
      () => { int end = Save.Write().Length; Monde.Ok(half > 0 && end < half * 1.15, "annees de jeu : la sauvegarde ne grossit plus entre " + days / 2 + " jours (" + half / 1024 + " Ko) et " + days + " jours (" + end / 1024 + " Ko)"); });

    // Une ville immense, ou chaque Sim a des listes pleines : entretien quotidien, voyage et enregistrement.
    Case("sauvegarde-enorme", () => { for (int i = 0; i < 1500 * Size; i++) { var s = Monde.NewSim(null, CASAgeGenderFlags.Adult); var st = Store.Get(s.SimDescription.SimDescriptionId);
          for (int k = 0; k < 80; k++) { if (k < 20) { var m = new MemoryEntry(); m.Kind = k % 7; m.OtherId = (ulong)(1000 + k); m.OtherName = "Un nom"; m.Strength = 10f; m.Hour = 50f + k; st.Memories.Add(m); st.Exposure[(ulong)k] = 8f; st.ExposureHour[(ulong)k] = 90f; }
            if (k < 8) st.Rumors.Add(new RumorEntry { CulpritId = (ulong)k + 1, VictimId = 2, Strength = 9f, Hour = k, CulpritName = "Un nom", VictimName = "Un nom" }); if (k < 12) { var f = new Feeling(); f.Label = "Un sentiment " + k; f.Until = 500f; st.Feelings.Add(f); } var e = new LifeEntry(); e.Key = "LifeAge"; e.Arg = "Un nom"; e.Hour = k; st.Life.Add(e); } } },
      () => { EmotionEngine.DailyDecay(); foreach (ulong id in Store.Ids()) Store.Find(id).Shift(1000f); byte[] data = Save.Write(); Store.Clear(); Save.Read(data); },
      () => Monde.Ok(Store.Ids().Count == 1500 * Size && Save.Lost.Count == 0 && Store.Get(1000).Memories.Count == 20, "sauvegarde enorme : " + Store.Ids().Count + " Sims relus en entier"));
    return Monde.Failed;
  }
}
