using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Qui attire ce Sim. Auto = ce que le jeu en sait deja. Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum Attracted { Auto = 0, Men, Women, Both, Nobody }

    // Comment il aime. Meme regle.
    public enum LoveStyle { Full = 0, Asexual, Aromantic }

    // Ce qui peut plaire ou refroidir. Aucune reference au jeu : teste par tests/TasteTests.cs.
    // La couleur de peau n'est volontairement pas un critere, ni l'orientation : elle passe avant, dans Orientation.
    public static class TasteRules
    {
        // Ne pas changer les numeros : ils sont dans les sauvegardes.
        public const int Hair = 13, Eyes = 19, Beard = 24, Glasses = 25, Jewels = 26, Makeup = 27, Dressy = 28;
        public const int Count = 38;

        // Au hasard : une chose qui se voit, un trait de caractere, et ce qui refroidit n'est jamais physique.
        // Le joueur, lui, choisit parmi tout.
        private static readonly int[] sLooks = new int[] { 0, 1, 2, 13, 14, 15, 16, 19, 20, 21, 25 };
        private static readonly int[] sInside = new int[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 29, 30, 31, 34 };
        private static readonly int[] sTurnOffs = new int[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 30, 33, 34, 36, 37 };

        // Categories de la page de choix : cheveux, yeux, allure, caractere, talents et vie. Neuf criteres au plus.
        public static readonly int[][] Groups = new int[][]
        {
            new int[] { 13, 14, 15, 16, 17, 18 },
            new int[] { 19, 20, 21, 22, 23 },
            new int[] { 0, 1, 2, Beard, Glasses, Jewels, Makeup, Dressy, 35 },
            new int[] { 3, 6, 7, 10, 11, 12, 31, 36, 37 },
            new int[] { 4, 5, 8, 9, 29, 30, 32, 33, 34 }
        };

        public static int GroupOf(int taste)
        {
            for (int i = 0; i < Groups.Length; i++) if (System.Array.IndexOf(Groups[i], taste) >= 0) return i;
            return -1;
        }

        public static bool IsLook(int taste) { return taste >= 0 && taste <= 2 || taste >= Hair && taste <= Dressy; }

        // Un ado ne choisit que du caractere et des talents : rien de physique, rien de l'audace en amour.
        public static bool ForTeen(int taste) { int g = GroupOf(taste); return g >= 3 && taste != 12; }

        public static int[] Teen(int[] t)
        {
            for (int i = 0; i < t.Length; i++) if (t[i] >= 0 && !ForTeen(t[i])) t[i] = -1;
            return t;
        }

        public const int Likes = 4, Slots = 6; // cases 0 a 3 : ce qui plait ; 4 et 5 : ce qui refroidit

        // Trois ou quatre attirances, une ou deux repulsions ; -1 : case vide.
        // Les cases 0, 1 et 4 suivent l'ancien tirage : un Sim garde les gouts qu'il avait quand il n'y en avait que trois.
        public static int[] Draw(ulong id)
        {
            int[] t = new int[] { -1, -1, -1, -1, -1, -1 };
            t[0] = sLooks[EmotionResolver.Mix(id, 1) % (uint)sLooks.Length];
            t[1] = sInside[EmotionResolver.Mix(id, 2) % (uint)sInside.Length];
            Add(t, 4, sTurnOffs, EmotionResolver.Mix(id, 3));
            uint more = EmotionResolver.Mix(id, 6);
            Add(t, 2, sLooks, EmotionResolver.Mix(id, 7));
            if ((more & 1) != 0) Add(t, 3, sInside, EmotionResolver.Mix(id, 8));
            if ((more & 2) != 0) Add(t, 5, sTurnOffs, EmotionResolver.Mix(id, 9));
            return t;
        }

        private static void Add(int[] t, int slot, int[] from, uint n)
        {
            int taste;
            do taste = from[n++ % (uint)from.Length]; while (System.Array.IndexOf(t, taste) >= 0);
            t[slot] = taste;
        }

        // ----- Orientation -----

        public static bool Includes(Attracted a, bool male)
        {
            return a == Attracted.Both || a == (male ? Attracted.Men : Attracted.Women);
        }

        // Meme calcul que CheckAutonomousGenderPreference, pour un seul des deux Sims.
        public static bool GameWants(int preference, bool sameSex, bool sameSexAllowed)
        {
            return preference > 0 || preference == 0 && (!sameSex || sameSexAllowed);
        }

        public static bool Desires(Attracted a, LoveStyle s) { return a != Attracted.Nobody && s != LoveStyle.Asexual; }
        public static bool FallsInLove(Attracted a, LoveStyle s) { return a != Attracted.Nobody && s != LoveStyle.Aromantic; }

        // Ce que devient une emotion d'adulte pour ce Sim : jamais un malaise, seulement une autre facon de vivre le moment.
        public static Emotion Suit(Emotion e, bool desires, bool loves)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Desire: return desires ? e : loves ? Emotion.Flirty : Emotion.Happy;
                case Emotion.Craving: return desires ? e : Emotion.Fine;
                case Emotion.Fulfilled: return desires ? e : Emotion.Happy;
                case Emotion.InLove: return loves ? e : Emotion.Happy;
            }
            return e;
        }

        // ----- Couleurs, d'apres ce que le jeu affiche -----

        private static void Hsv(int r, int g, int b, out float h, out float s, out float v)
        {
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max / 255f;
            s = max <= 0f ? 0f : d / max;
            if (d <= 0f) h = 0f;
            else if (max == r) h = 60f * (g - b) / d;
            else if (max == g) h = 60f * (b - r) / d + 120f;
            else h = 60f * (r - g) / d + 240f;
            if (h < 0f) h += 360f;
        }

        // Blonds, bruns, noirs, roux, gris ou blancs, couleur vive.
        public static int HairOf(int r, int g, int b)
        {
            float h, s, v;
            Hsv(r, g, b, out h, out s, out v);
            if (v < 0.16f) return Hair + 2;
            if (s < 0.16f) return v < 0.35f ? Hair + 2 : Hair + 4;
            if (h > 60f && h < 340f) return v < 0.22f ? Hair + 2 : Hair + 5;
            if (h >= 340f || h < 8f) return v < 0.45f ? Hair + 1 : s > 0.75f ? Hair + 5 : Hair + 3;
            if (h < 24f && s >= 0.6f && v >= 0.4f) return Hair + 3;
            return v >= 0.58f ? Hair : Hair + 1;
        }

        // Bleus, verts, marron, gris, couleur etonnante.
        public static int EyesOf(int r, int g, int b)
        {
            float h, s, v;
            Hsv(r, g, b, out h, out s, out v);
            if (s < 0.14f) return v < 0.18f ? Eyes + 2 : Eyes + 3;
            if (h >= 170f && h < 260f) return Eyes;
            if (h >= 62f && h < 170f) return Eyes + 1;
            if (h >= 12f && h < 62f) return v > 0.85f && s > 0.75f ? Eyes + 4 : Eyes + 2; // jaune vif : pas des yeux marron
            return v < 0.35f ? Eyes + 2 : Eyes + 4;
        }

        // ----- Reponses -----

        public static float AskChance(float liking) { return Math.Max(25f, Math.Min(95f, 50f + liking * 0.5f)); }
        public static bool Shares(float attraction) { return attraction >= 45f; }
    }
}
