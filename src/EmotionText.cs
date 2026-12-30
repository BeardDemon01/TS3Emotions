using System;
using System.Collections.Generic;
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

        public static void Reset() { sCache.Clear(); }

        // BuffInstance.BuffName est une cle, pas un texte : meme traduction que l'infobulle du jeu.
        public static string Moodlet(Sims3.Gameplay.Actors.Sim sim, Sims3.Gameplay.ActorSystems.BuffInstance buff)
        {
            string parameter = buff.BuffNameParameter3, text;
            string cacheKey = "buff" + (sim.IsFemale ? "F" : "M") + buff.BuffGuid;
            if (parameter == null && sCache.TryGetValue(cacheKey, out text)) return text;
            text = Localization.LocalizeString(sim.IsFemale, buff.mBuffName, new object[] { sim, parameter });
            // Texte absent (moodlet mal traduit d'un autre mod) : ne pas montrer la cle.
            if (string.IsNullOrEmpty(text) || text.StartsWith("Gameplay/")) text = "";
            if (parameter == null) sCache[cacheKey] = text;
            return text;
        }

        // %1, %2... sont remplaces par les arguments.
        public static string Get(string key, params string[] args)
        {
            string text;
            if (!sCache.TryGetValue(key, out text))
            {
                text = Source(key);
                if (string.IsNullOrEmpty(text)) text = key;
                sCache[key] = text;
            }
            for (int i = 0; i < args.Length; i++) text = text.Replace("%" + (i + 1), args[i] == null ? "" : args[i]);
            return text;
        }

        public static string Effect(Emotion e) { return Get("Effect" + (int)e); }

        public static string Name(Emotion e, int level, bool female)
        {
            if (level < 1) level = 1;
            if (level > 3) level = 3;
            return Get("Name" + (int)e + "_" + level + (female ? "F" : "M"));
        }

        public static string Memory(MemoryKind kind, string other)
        {
            if (string.IsNullOrEmpty(other)) other = Get("SomeoneClose");
            return Get("Memory" + (int)kind, other);
        }
    }
}
