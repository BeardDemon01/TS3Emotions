// Regles des interactions entre Sims liees a l'humeur. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // La facon dont l'autre recoit l'interaction. Textes : MoveGood + numero, MoveBad + numero.
    public enum MoveTone { Share = 0, Open, Vent, Heat, Comfort, Tease }

    // La categorie du menu social du jeu ou l'interaction se range (Moves.cs la traduit dans la langue du jeu).
    public enum MoveMenu { Friendly, Funny, Romantic, Mean }

    // Texte du menu : Move + Id. Jusqu'a Count, l'interaction d'origine de chaque emotion ; ensuite, toutes les autres.
    public class MoveRule
    {
        public int Id;
        public Emotion Mood;                    // emotion de celui qui agit ou, pour Comfort, de celui qui recoit
        public MoveTone Tone;
        public int MinLevel;
        public Emotion Gives = Emotion.Fine;    // ce que l'autre ressent si tout va bien
        public Emotion Hurts = Emotion.Fine;    // ce qu'il ressent sinon
        public float Liking;                    // en plus de l'effet du ton
        public float Doubt;                     // jalousie de celui qui agit
        public string[] Socials;                // gestes du jeu a essayer dans l'ordre

        public bool Basic { get { return Id <= EmotionResolver.Count; } }
    }

    public static class MoveRules
    {
        public const float Cooldown = 4f;       // la meme interaction avec le meme Sim
        public const int Pardon = 90;           // seulement envers quelqu'un a qui on a fait du tort

        private static readonly List<MoveRule> sAll = new List<MoveRule>();

        private static MoveRule Add(int id, Emotion mood, int level, MoveTone tone, Emotion gives, Emotion hurts, params string[] socials)
        {
            MoveRule r = new MoveRule();
            r.Id = id; r.Mood = mood; r.MinLevel = level; r.Tone = tone; r.Gives = gives; r.Hurts = hurts; r.Socials = socials;
            sAll.Add(r);
            return r;
        }

        // Ne pas changer les numeros : une interaction en attente est ecrite dans la sauvegarde. Moins de 100 (Moves.Key).
        static MoveRules()
        {
            const Emotion none = Emotion.Fine;
            Add(31, Emotion.Happy, 1, MoveTone.Share, Emotion.Happy, none, "Compliment", "Chat");
            Add(32, Emotion.Happy, 2, MoveTone.Share, Emotion.Happy, Emotion.Bored, "Chat");
            Add(33, Emotion.Confident, 1, MoveTone.Share, Emotion.Inspired, Emotion.Bored, "Brag", "Chat");
            Add(34, Emotion.Confident, 2, MoveTone.Share, Emotion.Confident, Emotion.Tense, "Cheer Up", "Compliment", "Chat");
            Add(35, Emotion.Energized, 1, MoveTone.Tease, Emotion.Energized, Emotion.Tense, "Chat");
            Add(36, Emotion.Energized, 2, MoveTone.Share, Emotion.Playful, Emotion.Uncomfortable, "Tell Joke", "Chat");
            Add(37, Emotion.Flirty, 1, MoveTone.Heat, Emotion.Flirty, none, "Compliment Appearance", "Flirt");
            Add(38, Emotion.Flirty, 2, MoveTone.Heat, Emotion.Flirty, none, "Flirt", "Compliment Appearance");
            Add(39, Emotion.Focused, 1, MoveTone.Share, Emotion.Focused, Emotion.Bored, "Chat");
            Add(40, Emotion.Focused, 2, MoveTone.Share, Emotion.Confident, Emotion.Tense, "Chat");
            Add(41, Emotion.Inspired, 1, MoveTone.Share, Emotion.Inspired, Emotion.Bored, "Chat");
            Add(42, Emotion.Inspired, 2, MoveTone.Share, Emotion.Happy, Emotion.Embarrassed, "Tell Dramatic Story", "Chat");
            Add(43, Emotion.Playful, 1, MoveTone.Tease, Emotion.Playful, Emotion.Embarrassed, "Tell Joke", "Chat");
            Add(44, Emotion.Playful, 2, MoveTone.Tease, Emotion.Playful, Emotion.Angry, "Tell Inside Joke", "Tell Joke", "Chat");
            Add(45, Emotion.Angry, 1, MoveTone.Vent, Emotion.Tense, Emotion.Tense, "Complain", "Chat");
            Add(46, Emotion.Angry, 2, MoveTone.Vent, Emotion.Tense, Emotion.Angry, "Insult", "Argue").Liking = -6f;
            Add(47, Emotion.Bored, 1, MoveTone.Open, none, Emotion.Bored, "Complain", "Chat");
            Add(48, Emotion.Bored, 2, MoveTone.Open, Emotion.Inspired, none, "Gossip", "Chat");
            Add(49, Emotion.Dazed, 1, MoveTone.Tease, Emotion.Playful, Emotion.Embarrassed, "Chat");
            Add(50, Emotion.Dazed, 2, MoveTone.Open, none, none, "Chat");
            Add(51, Emotion.Embarrassed, 1, MoveTone.Open, Emotion.Playful, none, "Tell Joke", "Chat");
            Add(52, Emotion.Embarrassed, 2, MoveTone.Open, none, Emotion.Bored, "Chat");
            Add(53, Emotion.Sad, 1, MoveTone.Open, none, none, "Reveal Secret", "Chat");
            Add(54, Emotion.Sad, 2, MoveTone.Open, none, none, "Friendly Hug", "Chat");
            Add(55, Emotion.Scared, 1, MoveTone.Open, none, none, "Reveal Secret", "Chat");
            Add(56, Emotion.Scared, 2, MoveTone.Open, Emotion.Confident, none, "Friendly Hug", "Chat");
            Add(57, Emotion.Tense, 1, MoveTone.Open, none, Emotion.Bored, "Complain", "Chat");
            Add(58, Emotion.Tense, 2, MoveTone.Open, Emotion.Confident, none, "Chat");
            Add(59, Emotion.Uncomfortable, 1, MoveTone.Open, none, Emotion.Bored, "Complain", "Chat");
            Add(60, Emotion.Uncomfortable, 2, MoveTone.Open, none, none, "Chat");
            Add(61, Emotion.Desire, 1, MoveTone.Heat, Emotion.Flirty, none, "Compliment Appearance", "Flirt");
            Add(62, Emotion.Desire, 2, MoveTone.Heat, Emotion.Desire, none, "Flirt");
            Add(63, Emotion.InLove, 1, MoveTone.Heat, Emotion.InLove, none, "Gaze Into Eyes", "Flirt");
            Add(64, Emotion.InLove, 2, MoveTone.Heat, Emotion.InLove, none, "Cuddle", "Flirt");
            Add(65, Emotion.Jealous, 1, MoveTone.Open, none, Emotion.Tense, "Reveal Secret", "Chat").Doubt = -25f;
            Add(66, Emotion.Jealous, 2, MoveTone.Vent, Emotion.Embarrassed, Emotion.Angry, "Argue", "Chat").Doubt = -5f;
            Add(67, Emotion.Craving, 1, MoveTone.Heat, Emotion.InLove, none, "Cuddle", "Gaze Into Eyes", "Flirt");
            Add(68, Emotion.Craving, 2, MoveTone.Heat, Emotion.Desire, none, "Flirt");
            Add(69, Emotion.Fulfilled, 1, MoveTone.Heat, Emotion.InLove, none, "Gaze Into Eyes", "Flirt");
            Add(70, Emotion.Fulfilled, 2, MoveTone.Heat, Emotion.Happy, none, "Whisper in Ear", "Flirt");
            Add(71, Emotion.Proud, 1, MoveTone.Share, Emotion.Happy, none, "Compliment", "Chat");
            Add(72, Emotion.Proud, 2, MoveTone.Share, Emotion.Inspired, Emotion.Tense, "Brag", "Chat");
            Add(73, Emotion.Nostalgic, 1, MoveTone.Share, Emotion.Nostalgic, Emotion.Bored, "Chat");
            Add(74, Emotion.Nostalgic, 2, MoveTone.Open, Emotion.Happy, none, "Reveal Secret", "Chat");
            Add(75, Emotion.Curious, 1, MoveTone.Share, Emotion.Curious, Emotion.Bored, "Chat");
            Add(76, Emotion.Curious, 2, MoveTone.Tease, Emotion.Playful, Emotion.Embarrassed, "Gossip", "Chat");
            Add(77, Emotion.Relieved, 1, MoveTone.Share, Emotion.Happy, none, "Chat");
            Add(78, Emotion.Relieved, 2, MoveTone.Share, Emotion.Proud, none, "Friendly Hug", "Chat");
            Add(79, Emotion.Guilty, 1, MoveTone.Open, none, none, "Reveal Secret", "Chat");
            Add(Pardon, Emotion.Guilty, 1, MoveTone.Open, Emotion.Relieved, Emotion.Angry, "Apologize");
            Add(91, Emotion.Lonely, 1, MoveTone.Open, Emotion.Happy, none, "Chat");
            Add(92, Emotion.Lonely, 2, MoveTone.Open, none, Emotion.Tense, "Friendly Hug", "Chat");
            // Selon l'humeur de l'autre.
            Add(80, Emotion.Sad, 1, MoveTone.Comfort, none, none, "Friendly Hug", "Cheer Up", "Chat");
            Add(81, Emotion.Angry, 1, MoveTone.Comfort, none, Emotion.Angry, "Calm Down", "Chat");
            Add(82, Emotion.Scared, 1, MoveTone.Comfort, Emotion.Confident, none, "Friendly Hug", "Chat");
            Add(83, Emotion.Tense, 1, MoveTone.Comfort, none, Emotion.Tense, "Cheer Up", "Chat");
            Add(84, Emotion.Embarrassed, 1, MoveTone.Comfort, Emotion.Confident, Emotion.Embarrassed, "Compliment", "Chat");
            Add(85, Emotion.Bored, 1, MoveTone.Comfort, Emotion.Playful, Emotion.Bored, "Tell Joke", "Chat");
            Add(86, Emotion.Dazed, 1, MoveTone.Comfort, none, none, "Chat");
            Add(87, Emotion.Uncomfortable, 1, MoveTone.Comfort, none, none, "Chat");
            Add(88, Emotion.Guilty, 1, MoveTone.Comfort, Emotion.Relieved, none, "Cheer Up", "Chat");
            Add(89, Emotion.Lonely, 1, MoveTone.Comfort, Emotion.Happy, none, "Friendly Hug", "Chat");
        }

        public static List<MoveRule> All { get { return sAll; } }

        public static MoveRule Of(int id) { return sAll.Find(delegate(MoveRule r) { return r.Id == id; }); }

        // Ce que cette emotion, a ce niveau, permet de faire vers un autre Sim.
        public static List<MoveRule> For(Emotion mood, int level)
        {
            return sAll.FindAll(delegate(MoveRule r) { return r.Tone != MoveTone.Comfort && r.Mood == mood && level >= r.MinLevel; });
        }

        // Ce que l'on peut faire pour quelqu'un qui ressent cela. null = rien.
        public static MoveRule ComfortFor(Emotion mood)
        {
            return sAll.Find(delegate(MoveRule r) { return r.Tone == MoveTone.Comfort && r.Mood == mood; });
        }

        // La ou le jeu rangerait cette interaction : selon ce qu'elle fait, pas selon l'emotion.
        public static MoveMenu MenuOf(MoveRule r)
        {
            if (r.Basic)
                switch (r.Mood)
                {
                    case Emotion.Angry:
                    case Emotion.Jealous: return MoveMenu.Mean;      // vider son sac, demander des comptes
                    case Emotion.Playful: return MoveMenu.Funny;
                    case Emotion.Flirty:
                    case Emotion.Desire:
                    case Emotion.InLove:
                    case Emotion.Craving:
                    case Emotion.Fulfilled: return MoveMenu.Romantic;
                    default: return MoveMenu.Friendly;
                }
            switch (r.Id)
            {
                case 35:                                             // lancer un defi
                case 76: return MoveMenu.Friendly;                   // poser une question indiscrete
                case 51: return MoveMenu.Funny;                      // en rire ensemble
            }
            return r.Tone == MoveTone.Heat ? MoveMenu.Romantic : r.Tone == MoveTone.Vent ? MoveMenu.Mean
                : r.Tone == MoveTone.Tease ? MoveMenu.Funny : MoveMenu.Friendly;
        }

        // Chances que l'autre le prenne bien. other : son humeur ; nature : son caractere, en points.
        public static float Chance(MoveTone tone, float liking, Emotion other, float nature)
        {
            float c = tone == MoveTone.Comfort ? 60f : tone == MoveTone.Open ? 60f : tone == MoveTone.Vent ? 50f : 55f;
            c += liking * 0.4f + nature;
            switch (other)
            {
                case Emotion.Happy:
                case Emotion.Relieved:
                case Emotion.Playful: c += 15f; break;
                case Emotion.Lonely: if (tone != MoveTone.Heat) c += 15f; break; // trop content qu'on lui parle
                case Emotion.Angry: c -= tone == MoveTone.Comfort ? 10f : 30f; break;
                case Emotion.Tense:
                case Emotion.Jealous:
                case Emotion.Uncomfortable: if (tone != MoveTone.Comfort) c -= 15f; break;
                case Emotion.Sad:
                case Emotion.Scared: if (tone == MoveTone.Tease || tone == MoveTone.Share) c -= 15f; break;
            }
            return Math.Max(10f, Math.Min(95f, c));
        }
    }
}
