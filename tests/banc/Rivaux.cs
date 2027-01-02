// Rivalites et treves, de la premiere dispute a la paix, avec de vraies relations du jeu.
using System; using System.Collections.Generic; using Sims3.Gameplay.Actors; using Sims3.Gameplay.CAS; using Sims3.Gameplay.Socializing; using Sims3.SimIFace.CAS; using EmotionsTS3;
static class Rivaux {
  static ulong Id(Sim s) { return s.SimDescription.SimDescriptionId; }
  static SimState Of(Sim s) { return Store.Get(Id(s)); }
  static float Liking(Sim a, Sim b) { return Relationship.Get(a, b, false).LTR.Liking; }
  static FeudStage Stage(Sim a, Sim b) { return Feuds.StageOf(a.SimDescription, b.SimDescription); }
  static void Hurt(Sim victim, Sim by, MemoryKind k) { Memories.Add(victim, k, Id(by), by.FirstName); }
  static void Quarrel(Sim a, Sim b) { Hurt(a, b, MemoryKind.Fight); Hurt(b, a, MemoryKind.Fight); Monde.Wait(5f); Hurt(b, a, MemoryKind.Fight); Hurt(a, b, MemoryKind.Fight); }
  static void Days(int n) { for (int i = 0; i < n; i++) { Monde.Wait(24f); EmotionEngine.DailyDecay(); } }

  static int Main() {
    Monde.Open();
    try { Run(); } catch (Exception e) { Monde.Ok(false, e.ToString()); }
    return Monde.Failed;
  }
  static void Run() {
    var lot = Monde.NewLot(7); Func<CASAgeGenderFlags, Sim> mk = age => Monde.NewSim(lot, age);
    var a = mk(CASAgeGenderFlags.Adult); var b = mk(CASAgeGenderFlags.Adult); var mum = mk(CASAgeGenderFlags.Adult); var teen = mk(CASAgeGenderFlags.Teen); var kid = mk(CASAgeGenderFlags.Child);
    foreach (var x in Monde.Sims) foreach (var y in Monde.Sims) if (Id(x) < Id(y)) Monde.Know(x, y, 0f);
    Monde.Parent(mum, teen);

    for (int i = 0; i < 9; i++) Hurt(a, b, MemoryKind.Dispute);
    Monde.Ok(Stage(a, b) == FeudStage.None && Of(a).Feuds.Count == 1 && Of(b).Feuds.Count == 1, "neuf piques de suite : pas encore rivaux, mais note chez les deux");
    Days(12); Monde.Ok(Of(a).Feuds.Count == 0 && Of(b).Feuds.Count == 0, "une dispute isolee s'oublie");
    Quarrel(a, b);
    Monde.Ok(Feuds.Rivals(a.SimDescription, b.SimDescription) && Feuds.Rivals(b.SimDescription, a.SimDescription), "deux bagarres : rivaux, dans les deux sens");
    Monde.Ok(Liking(a, b) == -10f, "la relation baisse une seule fois : " + Liking(a, b));
    Monde.Ok(Of(a).Life.Exists(x => x.Key == "LifeRival") && Of(b).Life.Exists(x => x.Key == "LifeRival"), "la frise des deux le garde");
    Monde.Ok(Feuds.Journal(a, Of(a)).Contains("FeudNow"), "visible dans la fenetre de l'etat");
    var list = new List<Contribution>(); Feuds.AddContributions(a, Of(a), list); Monde.Ok(list.Count == 1 && list[0].Weight > 1f, "tendu en presence du rival");

    Quarrel(teen, mum); Monde.Ok(Stage(teen, mum) == FeudStage.None && Of(teen).Feuds.Count == 0, "parent et ado : jamais rivaux, Family.cs s'en charge");
    Quarrel(kid, teen); Monde.Ok(Stage(kid, teen) == FeudStage.Rival && !Feuds.Find(kid, teen).Exists(r => r.Id == FeudRules.Taunt || r.Id == FeudRules.Gift), "enfant : ni provocation, ni cadeau payant");
    Monde.Ok(Feuds.Find(a, b).Exists(r => r.Id == FeudRules.Offer) && !Feuds.Find(a, b).Exists(r => r.Id == FeudRules.Bury) && Feuds.Find(a, mum).Count == 0, "menu : la treve d'abord, et rien envers les autres");

    Days(9); Monde.Ok(Stage(a, b) == FeudStage.Rival, "neuf jours de calme : toujours rivaux");
    Feuds.Apply(a, b, FeudRules.Of(FeudRules.Offer), false); Monde.Ok(Stage(a, b) == FeudStage.Rival && Feuds.Find(a, b).Count == 0 && Feuds.Find(b, a).Count > 0, "refus : il faut attendre, mais l'autre peut essayer");
    Monde.Wait(13f); Monde.Ok(Feuds.Find(a, b).Count > 0, "douze heures plus tard : nouvel essai");
    Feuds.Apply(a, b, FeudRules.Of(FeudRules.Sorry), true); Monde.Ok(Feuds.OnTruce(a.SimDescription, b.SimDescription) && Feuds.Find(b, a).TrueForAll(r => r.Id == FeudRules.Bury), "excuses acceptees : treve");
    Hurt(b, a, MemoryKind.Dispute); Monde.Ok(Stage(a, b) == FeudStage.Rival && Of(a).Feuds[0].Broken == 1 && Of(b).Feuds[0].Broken == 1, "une dispute rompt la treve");
    Monde.Wait(13f); Feuds.Apply(b, a, FeudRules.Of(FeudRules.Offer), true); float low = Liking(a, b); Monde.Wait(13f); Feuds.Apply(a, b, FeudRules.Of(FeudRules.Bury), true);
    Monde.Ok(Stage(a, b) == FeudStage.None && Of(a).Feuds.Count == 0 && Of(b).Feuds.Count == 0 && Liking(a, b) > low, "hache de guerre enterree : plus rien, et la relation remonte");
    Monde.Ok(Of(a).Life.Exists(x => x.Key == "LifeMended") && Of(b).Feelings.Exists(f => f.Emotion == (int)Emotion.Relieved), "soulages, et la frise le garde");

    Quarrel(a, b); Monde.Ok(Stage(a, b) == FeudStage.Rival, "ils peuvent redevenir rivaux");
    Feuds.Apply(a, b, FeudRules.Of(FeudRules.Offer), true); Days(4); Monde.Ok(Stage(a, b) == FeudStage.None, "treve tenue trois jours : paix");

    Lines(a, kid, teen);

    Quarrel(a, b); var s = Of(a); float clash = s.Feuds[0].LastClash; s.Shift(50f); Monde.Ok(Math.Abs(s.Feuds[0].LastClash - clash - 50f) < 0.01f && s.Feuds[0].LastTry >= 0f, "voyage : les heures suivent"); s.Shift(-50f);
    Store.Get(Id(b)).Feuds.Clear(); Monde.Ok(Feuds.Rivals(b.SimDescription, a.SimDescription), "une copie perdue : l'autre suffit");
    Save.Read(Save.Write()); Monde.Ok(Save.Lost.Count == 0 && Feuds.Rivals(a.SimDescription, b.SimDescription), "enregistre et relu");
    EmotionsTS3.Main.kFeuds = false; Monde.Ok(!Feuds.Rivals(a.SimDescription, b.SimDescription) && Feuds.Find(a, b).Count == 0 && Feuds.Journal(a, Of(a)) == "", "reglage : tout est coupe"); EmotionsTS3.Main.kFeuds = true;

    Days(150); Monde.Ok(Stage(a, b) == FeudStage.None, "hors du foyer joue, la ville finit par passer a autre chose");
    for (int i = 0; i < 30; i++) { var o = mk(CASAgeGenderFlags.Adult); Monde.Know(mum, o, 0f); if (i < 5) Quarrel(mum, o); else Hurt(mum, o, MemoryKind.Dispute); }
    Monde.Ok(Of(mum).Feuds.Count <= FeudRules.Max && Of(mum).Feuds.FindAll(f => f.Stage == (int)FeudStage.Rival).Count == 5, "au plus dix par Sim, sans perdre une rivalite");
  }

  // Un Sim qui quitte le miroir laisse la place : sinon la file reste bloquee pour tout le monde, jeu compris.
  static void Lines(Sim a, Sim kid, Sim gone) {
    var mirror = Monde.Raw<Sims3.Gameplay.Objects.Decorations.MirrorWallCountry>();
    mirror.Line = new Sims3.Gameplay.ActorSystems.SimQueue(Sims3.Gameplay.ActorSystems.SimQueue.WaitLocation.HangAroundNearObject, 2);
    Monde.Set(mirror, "mActorsUsingMe", new List<Sim>());
    Action<Sim> join = x => mirror.Line.mQueue.Add(new Sims3.Gameplay.ActorSystems.SimQueue.QueueRecord(x, 0f, 0));
    join(a); join(kid); AloneActs.Leave(a, mirror); Monde.Ok(mirror.Line.FirstSim == kid && mirror.Line.MemberCount() == 1, "file du miroir : celui qui part laisse la place au suivant");
    join(gone); mirror.mActorsUsingMe.Add(kid); AloneActs.FreeLine(mirror); Monde.Ok(mirror.Line.FirstSim == kid && mirror.Line.MemberCount() == 1, "file d'une ancienne sauvegarde : seul reste celui qui se sert du miroir");
  }
}
