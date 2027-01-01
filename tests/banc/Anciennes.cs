// Anciennes <fichiers de SaveWriter> : une partie enregistree par une version precedente se recharge, sans rien perdre ni planter.
// La lecture imite le jeu (champs retrouves par leur nom, le reste vide). Elle ne remplace pas un essai avec une vraie sauvegarde.
using System; using System.Collections.Generic; using System.IO; using Sims3.Gameplay.Utilities; using Sims3.SimIFace.CAS; using EmotionsTS3;
static class OldSaves {
  static int Main(string[] files) {
    Monde.Open(); var values = new HashSet<string>(Save.EnumValues());
    foreach (var file in files) {
      string v = Path.GetFileNameWithoutExtension(file); byte[] data = File.ReadAllBytes(file);
      Monde.New(); Save.Read(data); Monde.Ok(Save.Lost.Count == 0, v + " : rien de perdu a la lecture " + string.Join(" ; ", Save.Lost.ToArray()));
      var moved = new List<string>(); foreach (var line in File.ReadAllLines(file + ".enums")) if (!values.Contains(line)) moved.Add(line); Monde.Ok(moved.Count == 0, v + " : les nombres enregistres gardent leur sens " + string.Join(" ; ", moved.ToArray()));
      try { Play(v); } catch (Exception e) { Monde.Ok(false, v + " : " + e); }
    }
    Monde.Ok(files.Length > 0, files.Length + " versions relues"); return Monde.Failed;
  }
  static void Play(string v) {
    Store.sDisabled = false; var old = Store.Find(42); Monde.Ok(old != null && old.Memories.Count == 2 && old.Memories[0].Strength > 0f, v + " : le Sim retrouve ses souvenirs");
    string missing = ""; foreach (var f in typeof(SimState).GetFields()) if (!f.IsStatic && typeof(System.Collections.IEnumerable).IsAssignableFrom(f.FieldType) && f.FieldType != typeof(string) && f.GetValue(old) == null) missing += " " + f.Name; Monde.Ok(missing == "", v + " : SimState.Repair recree toutes les listes ajoutees depuis" + missing);
    var lot = Monde.NewLot(42); var sim = Monde.NewSim(lot, CASAgeGenderFlags.YoungAdult); var other = Monde.NewSim(lot, CASAgeGenderFlags.Adult); Monde.Set(sim.SimDescription, "mSimDescriptionId", 42UL); Monde.Know(sim, other, 50f);
    EmotionEngine.Update(sim); EmotionEngine.Update(other); Memories.Journal(old); Rumors.Journal(old); Timeline.Text(old); Insight.Sentence(other, sim); Rumors.Tell(sim, other); old.Shift(100f);
    for (int day = 0; day < 30; day++) { Monde.Wait(24f); EmotionEngine.DailyDecay(); EmotionEngine.Update(sim); EmotionEngine.Update(other); }
    Save.Read(Save.Write()); Monde.Ok(Save.Lost.Count == 0 && Store.Find(42) != null, v + " : un mois joue, puis enregistre et relu");
  }
}
