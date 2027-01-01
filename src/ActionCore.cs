// Regles des actions liees aux emotions. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Action en solo, reservee a une emotion. Texte : Solo + numero, SoloDone + numero.
    public class SoloRule
    {
        public Emotion Emotion;
        public int MinLevel = 1;
        public float Calm = 1f;                 // 1 = n'apaise pas ; 0.4 = il en reste 40 %
        public float Pressure;                  // emotions refoulees
        public Emotion Gives = Emotion.Fine;    // sentiment qui en sort
        public float Weight, Hours;
        public Emotion Room = Emotion.Fine;     // ce qu'en gardent les personnes presentes
        public float Home;                      // ambiance du foyer
        public float Doubt;                     // jalousie
    }

    // Action en solo reservee aux ados. Textes : Teen + numero, TeenDone + numero.
    public class TeenRule
    {
        public int Id;
        public float Calm, Pressure;
        public Emotion Gives;
        public Emotion[] Moods;

        public TeenRule(int id, float calm, float pressure, Emotion gives, params Emotion[] moods) { Id = id; Calm = calm; Pressure = pressure; Gives = gives; Moods = moods; }
        public bool Suits(Emotion e) { return Array.IndexOf(Moods, e) >= 0; }
    }

    // Une activite ordinaire du jeu qui agit sur l'emotion. Texte : Act + nom.
    public enum ActionKind
    {
        Sport, Meditation, Swim, Dance, SlowDance, Wash, Read, Paint, Music, Garden, Fish, Win, Lose, Burn, Repair,
        VideoGame, Tv, Stars, Clean, Learn, Speech, Toy, Mourn,
        Hug, CheerUp, Praise, Joke, // gestes recus d'un autre Sim
        Explore
    }

    // Une activite apaise d'abord ce qu'elle sait apaiser ; sinon, elle donne son emotion.
    public class ActionRule
    {
        public ActionKind Kind;
        public float Minutes;                   // duree minimum, pour les activites que le jeu signale en continu
        public Emotion Gives;                   // Fine = apaise seulement
        public float Weight;
        public float Calm = 1f;
        public Emotion[] Soothes;

        public ActionRule(ActionKind kind, float minutes, Emotion gives, float weight, float calm, params Emotion[] soothes)
        {
            Kind = kind; Minutes = minutes; Gives = gives; Weight = weight; Calm = calm; Soothes = soothes;
        }

        public bool Calms(Emotion e) { return Array.IndexOf(Soothes, e) >= 0; }
    }

    public static class ActionRules
    {
        public const float SoloCooldown = 12f;  // plus long que l'effet : une emotion ne s'entretient pas toute seule
        public const float Cooldown = 6f;
        public const float Hours = 3f;

        public static readonly TeenRule[] Teens = new TeenRule[]
        {
            new TeenRule(1, 1f, 0f, Emotion.Happy, Emotion.Flirty, Emotion.Happy, Emotion.Bored),                                    // revasser a son beguin
            new TeenRule(2, 0.6f, -25f, Emotion.Inspired, Emotion.Sad, Emotion.Embarrassed, Emotion.Tense, Emotion.Angry, Emotion.Scared, Emotion.Guilty, Emotion.Lonely), // ecrire dans son journal
            new TeenRule(3, 0.5f, -15f, Emotion.Fine, Emotion.Angry, Emotion.Tense, Emotion.Sad, Emotion.Bored, Emotion.Lonely)                      // ecouter de la musique
        };

        private static SoloRule Boost(Emotion e, float hours)
        {
            SoloRule r = new SoloRule();
            r.Emotion = e; r.Gives = e; r.Weight = 2.5f; r.Hours = hours;
            return r;
        }

        private static SoloRule Relief(Emotion e, float calm, float pressure)
        {
            SoloRule r = new SoloRule();
            r.Emotion = e; r.Calm = calm; r.Pressure = pressure;
            return r;
        }

        private static SoloRule Then(SoloRule r, Emotion gives, float weight, float hours)
        {
            r.Gives = gives; r.Weight = weight; r.Hours = hours;
            return r;
        }

        // Les regles ne dependent que de l'emotion : une par case, construite au premier appel.
        private static readonly SoloRule[] sSolo = new SoloRule[EmotionResolver.Count];

        // null = pas d'action pour cette emotion. Les emotions ajoutees n'en ont pas non plus.
        public static SoloRule Solo(Emotion e)
        {
            int i = (int)e;
            if (i < 1 || i >= sSolo.Length) return null;
            return sSolo[i] != null ? sSolo[i] : sSolo[i] = Build((Emotion)i);
        }

        private static SoloRule Build(Emotion e)
        {
            SoloRule r;
            switch (e)
            {
                case Emotion.Happy: r = Boost(e, 5f); r.Pressure = -10f; return r;
                case Emotion.Confident:
                case Emotion.Focused:
                case Emotion.Inspired:
                case Emotion.InLove: return Boost(e, 5f);
                case Emotion.Fulfilled: r = Boost(e, 4f); r.Home = 3f; return r;
                case Emotion.Energized: r = Boost(e, 3f); r.Pressure = -15f; r.Room = Emotion.Energized; return r;
                case Emotion.Playful: r = Boost(e, 3f); r.Room = Emotion.Playful; return r;
                case Emotion.Flirty: return Then(Relief(e, 1f, 0f), Emotion.Confident, 2.5f, 4f);
                case Emotion.Angry: r = Relief(e, 0.4f, -35f); r.MinLevel = 2; r.Room = Emotion.Tense; r.Home = -4f; return r;
                case Emotion.Sad: r = Relief(e, 0.5f, -35f); r.MinLevel = 2; return r;
                case Emotion.Bored: return Then(Relief(e, 0.4f, 0f), Emotion.Inspired, 1.8f, 4f);
                case Emotion.Dazed:
                case Emotion.Uncomfortable: return Relief(e, 0.5f, 0f);
                case Emotion.Embarrassed: return Then(Relief(e, 0.4f, -5f), Emotion.Playful, 1.2f, 2f);
                case Emotion.Scared: return Then(Relief(e, 0.4f, 0f), Emotion.Confident, 1.2f, 3f);
                case Emotion.Tense: return Relief(e, 0.5f, -15f);
                case Emotion.Desire: return Relief(e, 0.4f, 10f);
                case Emotion.Jealous: r = Relief(e, 0.5f, 15f); r.Doubt = -20f; return r;
                case Emotion.Craving: return Relief(e, 0.5f, 5f);
                case Emotion.Proud: return Boost(e, 5f);
                case Emotion.Nostalgic: return Boost(e, 4f);
                case Emotion.Curious: return Then(Relief(e, 1f, 0f), Emotion.Inspired, 2f, 4f);
                case Emotion.Relieved: r = Boost(e, 3f); r.Pressure = -20f; return r;
                case Emotion.Guilty: return Relief(e, 0.5f, -10f);
                case Emotion.Lonely: return Relief(e, 0.5f, 0f);
            }
            return null;
        }

        private static readonly ActionRule[] sRules = new ActionRule[]
        {
            new ActionRule(ActionKind.Sport, 30f, Emotion.Energized, 2f, 0.5f, Emotion.Angry, Emotion.Tense, Emotion.Jealous, Emotion.Craving),
            new ActionRule(ActionKind.Meditation, 30f, Emotion.Focused, 2.5f, 0.4f, Emotion.Angry, Emotion.Tense, Emotion.Scared, Emotion.Sad, Emotion.Jealous, Emotion.Dazed, Emotion.Guilty),
            new ActionRule(ActionKind.Swim, 20f, Emotion.Energized, 1.8f, 0.6f, Emotion.Tense, Emotion.Angry, Emotion.Bored),
            new ActionRule(ActionKind.Dance, 20f, Emotion.Playful, 2f, 0.6f, Emotion.Sad, Emotion.Bored, Emotion.Tense),
            new ActionRule(ActionKind.SlowDance, 0f, Emotion.Happy, 2f, 0.7f, Emotion.Sad, Emotion.Tense, Emotion.Lonely),
            new ActionRule(ActionKind.Wash, 8f, Emotion.Fine, 0f, 0.6f, Emotion.Uncomfortable, Emotion.Dazed, Emotion.Tense, Emotion.Desire),
            new ActionRule(ActionKind.Read, 0f, Emotion.Focused, 1.8f, 0.6f, Emotion.Bored, Emotion.Tense),
            new ActionRule(ActionKind.Paint, 45f, Emotion.Inspired, 2f, 0.6f, Emotion.Sad, Emotion.Bored),
            new ActionRule(ActionKind.Music, 30f, Emotion.Inspired, 2f, 0.6f, Emotion.Sad, Emotion.Angry, Emotion.Bored, Emotion.Craving),
            new ActionRule(ActionKind.Garden, 0f, Emotion.Happy, 1.2f, 0.7f, Emotion.Tense, Emotion.Angry, Emotion.Sad, Emotion.Guilty),
            new ActionRule(ActionKind.Fish, 45f, Emotion.Focused, 1.5f, 0.6f, Emotion.Tense, Emotion.Angry, Emotion.Scared),
            new ActionRule(ActionKind.Win, 0f, Emotion.Confident, 2.2f, 0.6f, Emotion.Embarrassed, Emotion.Bored),
            new ActionRule(ActionKind.Lose, 0f, Emotion.Tense, 1.5f, 1f),
            new ActionRule(ActionKind.Burn, 0f, Emotion.Embarrassed, 2f, 1f),
            new ActionRule(ActionKind.Repair, 0f, Emotion.Confident, 2f, 0.7f, Emotion.Bored),
            new ActionRule(ActionKind.VideoGame, 45f, Emotion.Playful, 1.8f, 0.5f, Emotion.Bored, Emotion.Sad),
            new ActionRule(ActionKind.Tv, 60f, Emotion.Fine, 0f, 0.6f, Emotion.Bored, Emotion.Tense),
            new ActionRule(ActionKind.Stars, 0f, Emotion.Inspired, 2f, 0.6f, Emotion.Tense, Emotion.Scared, Emotion.Bored),
            new ActionRule(ActionKind.Clean, 0f, Emotion.Fine, 0f, 0.8f, Emotion.Angry, Emotion.Tense, Emotion.Guilty),
            new ActionRule(ActionKind.Learn, 0f, Emotion.Proud, 2.5f, 0.6f, Emotion.Bored, Emotion.Embarrassed),
            new ActionRule(ActionKind.Speech, 0f, Emotion.Confident, 2f, 0.6f, Emotion.Embarrassed, Emotion.Scared),
            new ActionRule(ActionKind.Toy, 20f, Emotion.Playful, 1.8f, 0.6f, Emotion.Bored, Emotion.Sad, Emotion.Scared),
            new ActionRule(ActionKind.Mourn, 0f, Emotion.Fine, 0f, 0.6f, Emotion.Sad),
            new ActionRule(ActionKind.Hug, 0f, Emotion.Happy, 1.5f, 0.5f, Emotion.Sad, Emotion.Scared, Emotion.Tense, Emotion.Embarrassed, Emotion.Guilty, Emotion.Lonely),
            new ActionRule(ActionKind.CheerUp, 0f, Emotion.Happy, 1.2f, 0.5f, Emotion.Sad, Emotion.Tense, Emotion.Bored, Emotion.Scared, Emotion.Guilty, Emotion.Lonely),
            new ActionRule(ActionKind.Praise, 0f, Emotion.Confident, 1.8f, 0.6f, Emotion.Embarrassed),
            new ActionRule(ActionKind.Joke, 0f, Emotion.Playful, 1.8f, 0.6f, Emotion.Bored, Emotion.Tense, Emotion.Lonely),
            new ActionRule(ActionKind.Explore, 0f, Emotion.Curious, 2.5f, 0.6f, Emotion.Bored)
        };

        public static ActionRule Of(ActionKind kind) { return sRules[(int)kind]; }

        // Geste du jeu accepte -> effet sur celui qui le recoit.
        public static bool FromSocial(string social, out ActionKind kind)
        {
            kind = ActionKind.Hug;
            switch (social)
            {
                case "Friendly Hug": return true;
                case "Cheer Up": kind = ActionKind.CheerUp; return true;
                case "Compliment":
                case "Compliment Appearance": kind = ActionKind.Praise; return true;
                case "Tell Joke":
                case "Tell Inside Joke": kind = ActionKind.Joke; return true;
            }
            return false;
        }
    }

    // Le jeu signale une activite a chaque instant : ne compter qu'une vraie seance, puis laisser passer du temps.
    // Rien n'est sauvegarde : au pire, un effet peut revenir plus tot apres un chargement.
    public class ActionClock
    {
        private class Session { public float Start, Last, Next; }

        // Bouge a chaque minute de jeu, a chaque image et a chaque geste accomplit : les listes d'actions
        // que les menus reconstruisent se calculent une fois, puis tiennent jusqu'au prochain changement.
        private static int sVersion;
        public static int Version { get { return sVersion; } }
        public static void Changed() { sVersion++; }

        private const float kGap = 1f; // une heure sans nouvelles : c'est une autre seance
        private readonly Dictionary<ulong, Dictionary<int, Session>> mSims = new Dictionary<ulong, Dictionary<int, Session>>();

        public void Reset() { mSims.Clear(); Changed(); }

        private Session Get(ulong sim, int kind)
        {
            Dictionary<int, Session> all;
            Session s;
            if (!mSims.TryGetValue(sim, out all)) mSims[sim] = all = new Dictionary<int, Session>();
            if (!all.TryGetValue(kind, out s)) { all[kind] = s = new Session(); s.Last = s.Next = float.MinValue; }
            return s;
        }

        public bool Ready(ulong sim, int kind, float now) { return now >= Get(sim, kind).Next; }

        public void Use(ulong sim, int kind, float now, float cooldown) { Get(sim, kind).Next = now + cooldown; Changed(); }

        // Vrai une seule fois, quand la seance a assez dure.
        public bool Tick(ulong sim, int kind, float now, float minutes, float cooldown)
        {
            Session s = Get(sim, kind);
            if (now - s.Last > kGap || now < s.Last) s.Start = now;
            s.Last = now;
            if (now < s.Next || (now - s.Start) * 60f < minutes) return false;
            s.Next = now + cooldown;
            Changed();
            return true;
        }
    }
}
