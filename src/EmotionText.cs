using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Utilities;

namespace EmotionsTS3
{
    // Tous les textes viennent de strings/fr.txt et strings/en.txt, via les tables de langue du jeu.
    public static class EmotionText
    {
        public const string Prefix = "Gameplay/EmotionsTS3:";
        public delegate string Lookup(string key);
        public static Lookup Source = new Lookup(FromGame); // remplace dans le banc d'essai
        private static readonly Dictionary<string, string> sCache = new Dictionary<string, string>();

        private static string FromGame(string key) { return Localization.LocalizeString(Prefix + key, new object[0]); }

        public static void Reset() { sCache.Clear(); sParts.Clear(); }

        // BuffInstance.BuffName est une cle, pas un texte : meme traduction que l'infobulle du jeu.
        // Le nom traduit peut parler du Sim (son nom) et prendre un parametre : la cle les retient tous les deux.
        public static string Moodlet(Sims3.Gameplay.Actors.Sim sim, Sims3.Gameplay.ActorSystems.BuffInstance buff)
        {
            string parameter = buff.BuffNameParameter3, text;
            string cacheKey = "buff" + buff.BuffGuid + "s" + sim.SimDescription.SimDescriptionId
                + (sim.IsFemale ? "F" : "M") + "p" + parameter;
            if (sCache.TryGetValue(cacheKey, out text)) return text;
            text = Localization.LocalizeString(sim.IsFemale, buff.mBuffName, new object[] { sim, parameter });
            // Texte absent (moodlet mal traduit d'un autre mod) : ne pas montrer la cle.
            if (string.IsNullOrEmpty(text) || text.StartsWith("Gameplay/")) text = "";
            sCache[cacheKey] = text;
            return text;
        }

        // %1, %2... sont remplaces par les arguments. Les gabarits sont decoupes une fois : assembler les
        // morceaux coute une chaine, au lieu d'une par Replace.
        private static readonly Dictionary<string, string[]> sParts = new Dictionary<string, string[]>();

        public static string Get(string key, params string[] args)
        {
            string[] parts;
            if (!sParts.TryGetValue(key, out parts))
            {
                string text;
                if (!sCache.TryGetValue(key, out text))
                {
                    text = Source(key);
                    if (string.IsNullOrEmpty(text)) text = key;
                    sCache[key] = text;
                }
                sParts[key] = parts = Cut(text);
            }
            return Join(parts, args);
        }

        // Decoupe un gabarit : texte, chiffre du trou, texte, chiffre... Les trous sont %1 a %9.
        private static string[] Cut(string text)
        {
            List<string> parts = new List<string>();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '%' && i + 1 < text.Length && text[i + 1] >= '1' && text[i + 1] <= '9')
                {
                    parts.Add(sb.ToString());
                    sb.Length = 0;
                    parts.Add(text.Substring(i + 1, 1));
                    i++;
                }
                else sb.Append(c);
            }
            parts.Add(sb.ToString());
            return parts.ToArray();
        }

        private static string Join(string[] parts, string[] args)
        {
            if (parts.Length == 1) return parts[0];
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if ((i & 1) == 0) sb.Append(parts[i]);
                else
                {
                    int hole = parts[i][0] - '1';
                    if (hole < args.Length) sb.Append(args[hole] == null ? "" : args[hole]);
                    else sb.Append('%').Append(parts[i]); // pas d'argument pour ce trou : le laisser tel quel
                }
            }
            return sb.ToString();
        }

        public static string Effect(Emotion e)
        {
            CustomEmotion c = Emotions.Find(e);
            return c != null && c.Effect != null ? c.Effect : Get("Effect" + (int)Emotions.Base(e));
        }

        // Le sujet d'une oeuvre : "Apres l'amour"...
        public static string Art(Emotion e)
        {
            CustomEmotion c = Emotions.Find(e);
            return c != null && c.Art != null ? c.Art : Get("Art" + (int)Emotions.Base(e));
        }

        public static string Name(Emotion e, int level, bool female)
        {
            if (level < 1) level = 1;
            if (level > 3) level = 3;
            CustomEmotion c = Emotions.Find(e);
            if (c != null) return c.Names[level - 1 + (female ? 3 : 0)];
            return Get("Name" + (int)Emotions.Base(e) + "_" + level + (female ? "F" : "M"));
        }

        // Nom du menu : "Tristesse". Une emotion ajoutee n'a que son propre nom : "Nostalgique".
        public static string Menu(Emotion e, bool female)
        {
            return Emotions.Find(e) != null ? Name(e, 1, female) : Get("Pie" + (int)Emotions.Base(e));
        }

        // Un souvenir ajoute garde son titre, meme sans l'autre mod.
        public static string Memory(MemoryEntry m)
        {
            if (!CustomMemories.IsCustom(m.Kind)) return Memory((MemoryKind)m.Kind, m.OtherName);
            CustomMemory c = CustomMemories.Find(m.Key);
            return Fill(c != null ? c.Title : m.Title == null ? "" : m.Title, Other(m));
        }

        public static string Other(MemoryEntry m) { return string.IsNullOrEmpty(m.OtherName) ? Get("SomeoneClose") : m.OtherName; }

        // \n devient un retour a la ligne, comme dans strings/.
        public static string Fill(string text, params string[] args)
        {
            text = text.Replace("\\n", "\n");
            for (int i = 0; i < args.Length; i++) text = text.Replace("%" + (i + 1), args[i]);
            return text;
        }

        public static string Memory(MemoryKind kind, string other)
        {
            if (string.IsNullOrEmpty(other)) other = Get("SomeoneClose");
            return Get("Memory" + (int)kind, other);
        }
    }
}
