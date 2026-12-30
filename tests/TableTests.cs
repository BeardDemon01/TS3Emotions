using System;
using EmotionsTS3;
static class TableTests {
  static int fail;
  static void Ok(bool c, string n) { Console.WriteLine((c ? "OK    " : "ECHEC ") + n); if (!c) fail++; }
  static bool Hex(string s, ulong want) { ulong v; return EmotionTable.TryParseHex(s, out v) && v == want; }
  static bool Bad(string s) { ulong v; return !EmotionTable.TryParseHex(s, out v) && v == 0; }
  static int Main() {
    Ok(Hex("0x1234567890ABCDEF", 0x1234567890ABCDEFUL) && Hex("0Xff", 255) && Hex("0xFFFFFFFFFFFFFFFF", ulong.MaxValue), "identifiants 0x...");
    Ok(Hex("MonMoodlet=0xBD673252B81C7857", 0xBD673252B81C7857UL), "forme Nom=0x... des fichiers de moodlets");
    Ok(Bad(null) && Bad("") && Bad("0x") && Bad("0x0") && Bad("0xZZ") && Bad("0x12345678901234567") && Bad("Amused"), "identifiants illisibles refuses");
    Ok(EmotionTable.IsHex("0x1") && EmotionTable.IsHex("A=0x1") && !EmotionTable.IsHex("Amused") && !EmotionTable.IsHex(null), "nom du jeu ou identifiant");

    var t = new EmotionTable();
    t.Begin(null); t.Add("Amused", 1, Emotion.Playful, 2, false); t.Add("Comfy", 2, Emotion.Happy, 0.5f, true);
    t.Begin("A"); t.Add("Amused", 1, Emotion.Happy, 3, false); t.Add("0x9", 9, Emotion.Sad, 4, false);
    Ok(t.Entries.Count == 3 && t.Entries[1].Emotion == Emotion.Happy && t.Entries[1].Weight == 3 && t.Entries[2].Comfort, "un autre mod ajoute et remplace, le reste ne bouge pas");
    Ok(t.Extensions == 1 && t.ExtensionEntries == 2 && t.Problems.Count == 0, "remplacer le classement de base n'est pas un probleme");
    t.Begin("B"); t.Add("0x9", 9, Emotion.Angry, 1, false);
    Ok(t.Entries[9].Emotion == Emotion.Angry && t.Problems.Count == 1 && t.Problems[0].StartsWith("B:") && t.Problems[0].Contains(" A"), "deux mods en desaccord : le dernier gagne, et c'est signale");
    t.Begin("C"); t.Add("x", 10, Emotion.Sad, -5, false); t.Add("y", 11, Emotion.Sad, float.NaN, false); t.Add("z", 12, Emotion.Sad, 500, false);
    Ok(t.Entries[10].Weight == 0 && t.Entries[11].Weight == 0 && t.Entries[12].Weight == EmotionTable.MaxWeight, "poids aberrants bornes");
    return fail;
  }
}
