// Regles des rancunes, des rivalites et des treves. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum FeudStage { None = 0, Rival, Truce }

    // Un geste envers un rival. Textes : Feud + numero, FeudGood + numero, FeudBad + numero.
    public class FeudRule
    {
        public int Id;
        public FeudStage When;
        public MoveMenu Menu;
        public float Bonus;         // chances en plus
        public float Ease;          // ce qui reste des mauvais souvenirs si c'est accepte
        public string[] Socials;    // gestes du jeu a essayer dans l'ordre
    }

    public class FeudView
    {
        public float Liking, Grudge, QuietDays, Eased, Nature;
        public int Broken;
        public Emotion Mood;        // celle de l'autre
    }

    public static class FeudRules
    {
        public const int Offer = 1, Sorry = 2, Gift = 3, Taunt = 4, Bury = 5;
        public const float SameClash = 2f;      // heures : plusieurs piques de suite sont une seule dispute
        public const float Retry = 12f;         // heures entre deux gestes envers le meme Sim
        public const float TruceDays = 3f;      // sans dispute, la treve devient une paix
        public const int Max = 10;              // par Sim
        private const float kNeeded = 4f, kWeight = 5f;

        private static readonly List<FeudRule> sAll = new List<FeudRule>();

        private static void Add(int id, FeudStage when, MoveMenu menu, float bonus, float ease, params string[] socials)
        {
            FeudRule r = new FeudRule();
            r.Id = id; r.When = when; r.Menu = menu; r.Bonus = bonus; r.Ease = ease; r.Socials = socials;
            sAll.Add(r);
        }

        // Ne pas changer les numeros : une interaction en attente est ecrite dans la sauvegarde.
        static FeudRules()
        {
            Add(Offer, FeudStage.Rival, MoveMenu.Friendly, 20f, 0.8f, "Chat");
            Add(Sorry, FeudStage.Rival, MoveMenu.Friendly, 10f, 0.5f, "Apologize", "Chat");
            Add(Gift, FeudStage.Rival, MoveMenu.Friendly, 30f, 0.6f, "Compliment", "Chat");
            Add(Taunt, FeudStage.Rival, MoveMenu.Mean, 0f, 1f, "Insult", "Argue");
            Add(Bury, FeudStage.Truce, MoveMenu.Friendly, 45f, 0.5f, "Friendly Hug", "Chat");
        }

        public static List<FeudRule> All { get { return sAll; } }

        public static FeudRule Of(int id) { return sAll.Find(delegate(FeudRule r) { return r.Id == id; }); }

        // Le total apres un heurt. lastWorth : le plus grave de la meme dispute ; gap : heures depuis.
        public static float Count(float clashes, float worth, float gap, ref float lastWorth)
        {
            if (gap >= 0f && gap < SameClash)
            {
                float more = Math.Max(0f, worth - lastWorth);
                lastWorth = Math.Max(lastWorth, worth);
                return clashes + more;
            }
            lastWorth = worth;
            return clashes + worth;
        }

        // Des heurts repetes, que les souvenirs des deux Sims retiennent encore. Des amis proches se pardonnent.
        public static bool Starts(float clashes, float grudge, float liking) { return clashes >= kNeeded && grudge >= kWeight && liking < 40f; }

        // Un heurt ancien compte de moins en moins.
        public static float Fade(float clashes) { clashes *= 0.85f; return clashes < 0.5f ? 0f : clashes; }

        public static float Chance(FeudRule r, FeudView v)
        {
            float c = 35f + r.Bonus + v.Liking * 0.2f - Math.Min(25f, v.Grudge * 1.5f) + Math.Min(20f, Math.Max(0f, v.QuietDays) * 3f) - v.Broken * 10f + v.Eased + v.Nature;
            switch (v.Mood)
            {
                case Emotion.Angry: c -= 30f; break;
                case Emotion.Tense: c -= 10f; break;
                case Emotion.Happy:
                case Emotion.Playful:
                case Emotion.Relieved:
                case Emotion.Guilty:
                case Emotion.Lonely: c += 15f; break;
            }
            return Math.Max(5f, Math.Min(95f, c));
        }

        // La paix ramene une relation tres basse vers zero, sans en faire une amitie.
        public static float PeaceLiking(float liking) { return 10f + (liking < 0f ? -liking * 0.6f : 0f); }
    }
}
