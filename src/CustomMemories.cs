using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum MemoryNature { Good = 0, Painful, Grudge }

    // Un souvenir decrit par un autre mod.
    public class CustomMemory
    {
        public string Key;
        public Emotion Emotion;
        public float Strength = 5f;
        public MemoryNature Nature;
        public float Days = 1f;             // entre deux souvenirs identiques
        public string Title, Text;          // %1 dans le titre ; %1 et %2 dans le texte, comme les souvenirs du mod
        public string TalkWith, TalkAbout;  // null = pas de conversation
    }

    // Lit les souvenirs decrits par d'autres mods : balises <CustomMemory> de leur fichier XML.
    public static class CustomMemories
    {
        // Kind = kFirst + gravite, de 1 a 10 : la gravite reste connue sans l'autre mod, meme dans le livre du jeu.
        // Ne pas changer : valeurs ecrites dans les sauvegardes.
        public const int kFirst = 100, kGravities = 10;

        private static readonly Dictionary<string, CustomMemory> sAll = new Dictionary<string, CustomMemory>();
        private static readonly Dictionary<ulong, List<CustomMemory>> sMoodlets = new Dictionary<ulong, List<CustomMemory>>();

        public static int Count { get { return sAll.Count; } }
        public static void Clear() { sAll.Clear(); sMoodlets.Clear(); }

        public static bool IsCustom(int kind) { return kind > kFirst && kind <= kFirst + kGravities; }

        // null si ce n'est pas un souvenir ajoute, ou si son mod a ete retire.
        public static CustomMemory Find(string key)
        {
            CustomMemory c;
            return key != null && sAll.TryGetValue(key.ToLowerInvariant(), out c) ? c : null;
        }

        public static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = EmotionMap.Rows(data, "CustomMemory");
            if (rows == null) return false;
            string locale = StringTable.GetLocale();
            foreach (XmlDbRow row in rows.Rows)
            {
                string key = row.GetString("Key");
                if (string.IsNullOrEmpty(key)) continue;
                if (!CustomSettings.Allows(table, row, "memory " + key)) continue;
                CustomMemory c = new CustomMemory();
                c.Key = key;
                string problem = Emotions.CheckKey(key), nature = CustomEmotions.Text(row, "Nature", null);
                c.Title = CustomEmotions.Text(row, "Title", locale);
                c.Text = CustomEmotions.Text(row, "Text", locale);
                c.TalkWith = CustomEmotions.Text(row, "TalkWith", locale);
                c.TalkAbout = CustomEmotions.Text(row, "TalkAbout", locale);
                c.Strength = Math.Max(1f, Math.Min(10f, Number(row, "Strength", 5f)));
                c.Days = Math.Max(0f, Number(row, "Days", 1f));
                if (problem == null && sAll.ContainsKey(key.ToLowerInvariant())) problem = "already defined by another table";
                if (problem == null && c.Title == null) problem = "Title is missing";
                if (problem == null && (!EmotionMap.TryParseEmotion(row.GetString("Emotion"), out c.Emotion) || c.Emotion == Emotion.Fine)) problem = "unknown emotion";
                if (problem == null && nature != null && !ParserFunctions.TryParseEnum<MemoryNature>(nature, out c.Nature, MemoryNature.Good)) problem = "Nature must be Good, Painful or Grudge";
                if (problem != null) { table.Problem("memory " + key + " refused: " + problem); continue; }
                sAll[key.ToLowerInvariant()] = c;

                string moodlets = CustomEmotions.Text(row, "Moodlet", null);
                if (moodlets == null) continue;
                foreach (string part in moodlets.Split(','))
                {
                    ulong guid = EmotionMap.ParseMoodlet(part.Trim());
                    if (guid == 0) { table.Problem(key + ": unknown moodlet " + part.Trim()); continue; }
                    List<CustomMemory> list;
                    if (!sMoodlets.TryGetValue(guid, out list)) sMoodlets[guid] = list = new List<CustomMemory>();
                    if (!list.Contains(c)) list.Add(c);
                }
            }
            return true;
        }

        private static float Number(XmlDbRow row, string column, float normal)
        {
            string text = row.GetString(column);
            return string.IsNullOrEmpty(text) ? normal : ParserFunctions.ParseFloat(text, normal);
        }

        // Un moodlet qui vient d'arriver laisse son souvenir. Tant qu'il est la, ou renouvele, il n'en laisse pas d'autre.
        public static void NoteMoodlets(Sim sim, SimState state)
        {
            for (int i = state.Triggers.Count - 1; i >= 0; i--)
            {
                if (!sim.BuffManager.HasElement((BuffNames)state.Triggers[i])) state.Triggers.RemoveAt(i);
            }
            if (sMoodlets.Count == 0) return;
            List<CustomMemory> found = null;
            foreach (BuffInstance buff in sim.BuffManager.Buffs)
            {
                List<CustomMemory> list;
                if (buff == null || !sMoodlets.TryGetValue(buff.BuffGuid, out list) || state.Triggers.Contains(buff.BuffGuid)) continue;
                state.Triggers.Add(buff.BuffGuid);
                if (found == null) found = new List<CustomMemory>();
                found.AddRange(list);
            }
            if (found != null) foreach (CustomMemory c in found) Memories.Add(sim, c, null, "");
        }

        // Memes regles d'age que les souvenirs du mod : rien de romantique avec un enfant, ni entre un ado et un adulte, ni en famille.
        public static bool Suitable(Emotion emotion, Sim sim, Sim other, bool together)
        {
            bool adult = Emotions.IsAdult(emotion);
            if (!adult && Emotions.Base(emotion) != Emotion.Flirty) return true;
            if (adult ? !Intimacy.Adult(sim) : !sim.SimDescription.TeenOrAbove) return false;
            if (other == null) return true;
            SimDescription x = sim.SimDescription, y = other.SimDescription;
            if (y == null || (adult ? !Intimacy.Adult(other) : !y.TeenOrAbove)) return false;
            if (!together) return true; // seulement en parler
            return !(x.Genealogy != null && y.Genealogy != null && x.Genealogy.IsBloodRelated(y.Genealogy)) && x.CanHaveRomanceWith(y);
        }

        public static bool Allows(Sim sim, CustomMemory c, Sim other, string name)
        {
            if (Store.sDisabled || c == null || sim == other || !EmotionEngine.CanFeel(sim) || !Suitable(c.Emotion, sim, other, true)) return false;
            if (other != null && other.SimDescription == null) return false;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            if (state == null) return true;
            ulong id = other == null ? 0 : other.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            foreach (MemoryEntry m in state.Memories)
            {
                if (m.Key == c.Key && m.OtherId == id && (id != 0 || m.OtherName == name) && now - m.Hour < c.Days * 24f) return false;
            }
            return true;
        }
    }

    // Contrat public pour les autres mods, decrit dans docs/DEVELOPPEURS.md : ne plus changer ces methodes.
    // Un seul nom par methode : on les appelle par reflexion.
    public static class MemoryApi
    {
        private static readonly List<Action<object[]>> sListeners = new List<Action<object[]>>();

        // Donne a sim un souvenir decrit en XML. other : le Sim concerne, ou null. Faux si le souvenir est inconnu, trop recent ou deplace.
        public static bool Add(Sim sim, string key, Sim other)
        {
            return Plan(sim, key, other, other == null ? "" : other.FirstName);
        }

        // Pareil, a propos d'autre chose qu'un Sim : name remplace %1 dans le titre.
        public static bool AddNamed(Sim sim, string key, string name) { return Plan(sim, key, null, name == null ? "" : name); }

        // A la minute suivante : l'autre mod peut appeler au milieu d'une interaction, ou depuis Listen.
        private static bool Plan(Sim sim, string key, Sim other, string name)
        {
            CustomMemory c = CustomMemories.Find(key);
            if (!CustomMemories.Allows(sim, c, other, name)) return false;
            Later.Do(delegate { Memories.Add(sim, c, other, name); });
            return true;
        }

        // Les souvenirs de sim, du plus ancien au plus recent : "Fight", "MonPseudo_Concert"...
        public static string[] KeysOf(Sim sim)
        {
            List<string> keys = new List<string>();
            foreach (MemoryEntry m in Of(sim)) keys.Add(NameOf(m));
            return keys.ToArray();
        }

        // Force actuelle du souvenir le plus vif, de 0 (aucun) a 10. key null : n'importe lequel. other null : avec n'importe qui.
        public static float StrengthOf(Sim sim, string key, Sim other)
        {
            float best = 0f, now = EmotionEngine.Now();
            foreach (MemoryEntry m in Of(sim)) if (Matches(m, key, other)) best = Math.Max(best, m.Current(now));
            return best;
        }

        // Efface des souvenirs ajoutes par un mod, jamais ceux d'EmotionsTS3. Renvoie leur nombre.
        public static int Forget(Sim sim, string key, Sim other)
        {
            if (string.IsNullOrEmpty(key)) return 0;
            List<MemoryEntry> all = Of(sim);
            int count = 0;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                MemoryEntry m = all[i];
                if (!CustomMemories.IsCustom(m.Kind) || !Matches(m, key, other)) continue;
                MemoryBook.Remove(sim.SimDescription, m);
                all.RemoveAt(i);
                count++;
            }
            return count;
        }

        // heard recoit chaque nouveau souvenir : { Sim, nom du souvenir, SimDescriptionId de l'autre ou 0UL, son nom ou "" }.
        public static void Listen(Action<object[]> heard)
        {
            if (heard != null && !sListeners.Contains(heard)) sListeners.Add(heard);
        }

        internal static void Tell(Sim sim, MemoryEntry m)
        {
            foreach (Action<object[]> heard in sListeners.ToArray())
            {
                try { heard(new object[] { sim, NameOf(m), m.OtherId, m.OtherName == null ? "" : m.OtherName }); }
                catch (Exception ex) { Log.Error(ex); } // la panne d'un autre mod ne doit rien bloquer ici
            }
        }

        private static List<MemoryEntry> Of(Sim sim)
        {
            SimState state = Store.sDisabled || sim == null || sim.SimDescription == null ? null : Store.Find(sim.SimDescription.SimDescriptionId);
            return state == null ? new List<MemoryEntry>() : state.Memories;
        }

        private static string NameOf(MemoryEntry m) { return m.Key != null ? m.Key : ((MemoryKind)m.Kind).ToString(); }

        private static bool Matches(MemoryEntry m, string key, Sim other)
        {
            if (key != null && string.Compare(NameOf(m), key, StringComparison.OrdinalIgnoreCase) != 0) return false;
            return other == null || other.SimDescription != null && m.OtherId == other.SimDescription.SimDescriptionId;
        }
    }
}
