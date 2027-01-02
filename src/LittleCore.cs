// Emotions des bebes et des bambins : les regles seules. AUCUNE dependance au jeu, comme EmotionCore.cs.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ce qui arrive a un tout-petit. Les numeros servent aussi de delai (Little.sClock) et de texte (LittleCause).
    public enum Care { Snuggle = 1, Rock, Chat, Tickle, Toss, Play, Hug, Toy, Progress,
        Fell = 20, Startled, CandyStolen, Noise }

    public class CareRule
    {
        public readonly Care Id;
        public readonly Emotion Feels;
        public readonly float Weight, Hours;
        public readonly bool Soothes;       // un adulte s'occupe de lui : chagrin et peur s'en vont

        public CareRule(Care id, Emotion feels, float weight, float hours, bool soothes) { Id = id; Feels = feels; Weight = weight; Hours = hours; Soothes = soothes; }
    }

    public static class LittleRules
    {
        public const int MaxLevel = 2;          // "Terrifie", "Effondre" ou "Au supplice" ne sont pas pour eux
        public const float Linger = 0.5f;       // a cet age, tout passe plus vite encore que chez un enfant
        public const float Pause = 0.5f;        // heures pendant lesquelles le meme geste ne compte plus
        public const float GuiltAfter = 3f;     // heures de detresse avant que ses parents s'en veuillent

        public static readonly CareRule[] All = new CareRule[]
        {
            new CareRule(Care.Snuggle, Emotion.Happy, 3.2f, 3f, true),
            new CareRule(Care.Rock, Emotion.Happy, 3.2f, 3f, true),
            new CareRule(Care.Chat, Emotion.Curious, 3f, 2f, true),
            new CareRule(Care.Tickle, Emotion.Playful, 3.2f, 2f, true),
            new CareRule(Care.Toss, Emotion.Playful, 3.2f, 2f, true),
            new CareRule(Care.Play, Emotion.Playful, 3.2f, 2f, true),
            new CareRule(Care.Hug, Emotion.Happy, 3.2f, 3f, true),
            new CareRule(Care.Toy, Emotion.Curious, 2f, 1.5f, false),
            new CareRule(Care.Progress, Emotion.Proud, 3.5f, 4f, false),
            new CareRule(Care.Fell, Emotion.Sad, 3f, 1f, false),
            new CareRule(Care.Startled, Emotion.Scared, 3.2f, 1.5f, false),
            new CareRule(Care.CandyStolen, Emotion.Angry, 3f, 1.5f, false),
            new CareRule(Care.Noise, Emotion.Scared, 3.2f, 1.5f, false)
        };

        public static CareRule Of(Care id) { foreach (CareRule r in All) if (r.Id == id) return r; return null; }

        // Ce qu'il peut ressentir a son age. Un bebe : joyeux, triste, effraye ou mal a l'aise. Un bambin en connait dix.
        // Fine = rien : tout ce qui touche a la seduction, au couple ou aux regrets d'adulte disparait, sans equivalent.
        public static Emotion Suit(Emotion e, bool baby)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Happy:
                case Emotion.Relieved:
                case Emotion.Confident: return Emotion.Happy;
                case Emotion.Playful:
                case Emotion.Energized: return baby ? Emotion.Happy : Emotion.Playful;
                case Emotion.Curious:
                case Emotion.Focused:
                case Emotion.Inspired: return baby ? Emotion.Happy : Emotion.Curious;
                case Emotion.Proud: return baby ? Emotion.Happy : Emotion.Proud;
                case Emotion.Angry: return baby ? Emotion.Uncomfortable : Emotion.Angry;
                case Emotion.Lonely: return baby ? Emotion.Sad : Emotion.Lonely;
                case Emotion.Bored: return baby ? Emotion.Sad : Emotion.Bored;
                case Emotion.Sad:
                case Emotion.Embarrassed:
                case Emotion.Guilty: return Emotion.Sad;
                case Emotion.Scared: return Emotion.Scared;
                case Emotion.Tense:
                case Emotion.Dazed:         // fatigue
                case Emotion.Uncomfortable: return Emotion.Uncomfortable;
            }
            return Emotion.Fine;
        }

        public static void KeepSuitable(List<Contribution> list, bool baby)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i].Emotion = Suit(list[i].Emotion, baby);
                if (list[i].Emotion == Emotion.Fine) list.RemoveAt(i);
            }
        }

        // Ce qu'un moment avec un adulte efface. La faim, la fatigue et la couche, elles, viennent des besoins : un calin n'y suffit pas.
        public static bool Soothed(Emotion e)
        {
            e = Emotions.Base(e);
            return e == Emotion.Sad || e == Emotion.Scared || e == Emotion.Lonely || e == Emotion.Angry;
        }

        // ----- Ses parents, dans la meme piece -----

        // Fine = rien. crying : le jeu leur donne deja son propre moodlet, ne pas compter deux fois.
        public static Emotion ParentFeels(Emotion e, int level, bool crying)
        {
            if (level < 2) return Emotion.Fine;
            if (EmotionResolver.IsPleasant(e)) return Emotion.Happy;
            return EmotionResolver.IsHeavy(e) && !crying ? Emotion.Tense : Emotion.Fine;
        }

        public const float ParentWeight = 1.3f; // un niveau 1 a lui seul, jamais plus

        public static bool Distressed(Emotion e, int level) { return level >= 2 && EmotionResolver.IsHeavy(e); }
    }
}
