// Regles du caractere qui se construit dans l'enfance, et des questions posees au parent. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes. Textes : Value, ValueHigh et ValueLow + numero.
    public enum GrowthValue { Manners = 0, Responsibility, Empathy, Control, Conflict }

    // Ce qu'un enfant ou un ado fait de lui-meme, en dehors des conversations de famille.
    public enum Deed { Homework = 0, Copied, Chore, Curfew, Prank, Mean, Fight, Apology, Burst, Vent, Hold, Pause, Slam, Sulk,
        Potty, Walk, Speak, Cuddle } // bambin

    public class GrowthMark
    {
        public readonly float[] By;
        public GrowthMark(float manners, float responsibility, float empathy, float control, float conflict) { By = new float[] { manners, responsibility, empathy, control, conflict }; }
    }

    // Cinq valeurs, de -100 a 100. Elles bougent jusqu'a l'age adulte, puis celles qui sont marquees restent.
    public static class GrowthRules
    {
        public const int Count = 5;
        public const float Strong = 50f, Trait = 65f; // un point fort ou faible ; un trait du jeu propose a l'age adulte

        // Plus on est loin, plus c'est lent ; revenir vers le milieu reste facile.
        public static float Move(float value, float by)
        {
            if (value * by > 0f) by *= 1f - Math.Abs(value) / 150f;
            return Math.Max(-100f, Math.Min(100f, value + by));
        }

        // -1, 0 ou 1.
        public static int Side(float value) { return value >= Strong ? 1 : value <= -Strong ? -1 : 0; }

        // L'image de la jauge : 0 pour -100, steps pour 0, deux fois steps pour 100. Un point, meme petit, se voit deja.
        public static int Step(float value, int steps)
        {
            int n = (int)Math.Round(value * steps / 100f);
            if (n == 0 && Math.Abs(value) >= 1f) n = value > 0f ? 1 : -1;
            return Math.Max(0, Math.Min(2 * steps, n + steps));
        }

        public static GrowthMark Of(Deed d)
        {
            switch (d)
            {
                case Deed.Homework: return new GrowthMark(0, 4, 0, 1, 0);
                case Deed.Copied: return new GrowthMark(0, -5, 0, 0, 0);
                case Deed.Chore: return new GrowthMark(1, 2, 0, 0, 0);
                case Deed.Curfew: return new GrowthMark(0, -6, 0, -1, 0);
                case Deed.Prank: return new GrowthMark(-3, -2, -2, 0, 0);
                case Deed.Mean: return new GrowthMark(-2, 0, -3, -1, -1);
                case Deed.Fight: return new GrowthMark(-2, 0, -2, -6, -6);
                case Deed.Apology: return new GrowthMark(1, 1, 2, 0, 4);
                case Deed.Burst: return new GrowthMark(-1, 0, 0, -6, -2);
                case Deed.Vent: return new GrowthMark(0, 0, 0, -3, 0);
                case Deed.Hold: return new GrowthMark(1, 0, 0, 2, -1);
                case Deed.Pause: return new GrowthMark(0, 0, 0, 4, 1);
                case Deed.Slam: return new GrowthMark(-3, 0, 0, -4, -2);
                case Deed.Sulk: return new GrowthMark(0, 0, 0, 1, -3);
                case Deed.Potty: return new GrowthMark(1, 5, 0, 3, 0);
                case Deed.Walk: return new GrowthMark(0, 4, 0, 3, 0);
                case Deed.Speak: return new GrowthMark(3, 0, 1, 1, 4);
                case Deed.Cuddle: return new GrowthMark(0, 0, 2, 1, 0);
            }
            return new GrowthMark(0, 0, 0, 0, 0);
        }

        // Ce qu'une interaction "En famille..." apprend a l'enfant, selon qu'elle se passe bien ou mal. null = rien.
        public static GrowthMark OfTalk(int id, bool well)
        {
            switch (id)
            {
                case FamilyRules.Listen: return well ? new GrowthMark(0, 0, 3, 1, 2) : null;
                case FamilyRules.Limit: return well ? new GrowthMark(2, 4, 0, 2, 0) : new GrowthMark(0, 1, 0, -2, -1);
                case FamilyRules.Punish: return well ? new GrowthMark(2, 4, 0, 1, -1) : new GrowthMark(0, 0, -2, -2, -4);
                // Voir un adulte reconnaitre ses torts, c'est apprendre a le faire.
                case FamilyRules.Apologize: return well ? new GrowthMark(1, 2, 3, 0, 5) : new GrowthMark(0, 0, 1, 0, 1);
                case FamilyRules.Leave: return well ? new GrowthMark(0, 1, 0, 3, 0) : null;
                case FamilyRules.Freedom: return well ? new GrowthMark(0, 4, 0, 1, 0) : new GrowthMark(0, -4, 0, -1, 0);
                case FamilyRules.Youth: return well ? new GrowthMark(0, 0, 2, 0, 0) : null;
                case FamilyRules.MendParent:
                case FamilyRules.MendKid: return well ? new GrowthMark(0, 1, 4, 2, 8) : new GrowthMark(0, 0, 0, 0, 1);
                case FamilyRules.Confide: return well ? new GrowthMark(0, 0, 2, 2, 2) : null;
                case FamilyRules.Sorry: return new GrowthMark(2, 3, 3, 0, well ? 4 : 2);
                case FamilyRules.Reproach: return well ? new GrowthMark(0, 0, 0, 2, 4) : new GrowthMark(-1, 0, 0, -2, -1);
                case FamilyRules.TalkBack: return new GrowthMark(-4, 0, -1, -3, -2);
                case FamilyRules.AskFreedom: return well ? new GrowthMark(1, 1, 0, 0, 2) : null;
                case FamilyRules.Thank: return new GrowthMark(4, 0, 2, 0, 0);
                case FamilyRules.Lie: return new GrowthMark(0, -4, -2, 0, -2);
                case FamilyRules.LoveAnyway: return new GrowthMark(0, 0, 3, 1, 3);
            }
            return null;
        }

        // Le caractere de l'enfant pese dans les conversations, en points de chance.
        public static float Talk(IList<float> v, FamilyRule r)
        {
            if (r.FromParent) return v[(int)GrowthValue.Control] / 20f + v[(int)GrowthValue.Conflict] / 20f;
            float n = v[(int)GrowthValue.Manners] / 20f + v[(int)GrowthValue.Conflict] / 12f;
            return r.Id == FamilyRules.AskFreedom ? n + v[(int)GrowthValue.Responsibility] / 8f : n;
        }

        public static float Crisis(IList<float> v) { return -(v[(int)GrowthValue.Control] + v[(int)GrowthValue.Conflict]) * 0.05f; }

        // Sans empathie, on s'en veut moins.
        public static float Guilt(IList<float> v) { return 1f + v[(int)GrowthValue.Empathy] / 200f; }

        // Une fois adulte, seules les valeurs marquees comptent encore.
        private static float Part(IList<float> v, GrowthValue g, bool grown) { float x = v[(int)g]; return grown && Side(x) == 0 ? 0f : x / 100f; }

        public static float Contagion(IList<float> v, bool grown) { return 1f + 0.3f * Part(v, GrowthValue.Empathy, grown); }

        // Poids d'une emotion selon le caractere.
        public static float Feel(IList<float> v, Emotion e, bool grown)
        {
            switch (e)
            {
                case Emotion.Angry: return 1f - 0.25f * Part(v, GrowthValue.Control, grown);
                case Emotion.Tense: return 1f - 0.1f * Part(v, GrowthValue.Control, grown) - 0.15f * Part(v, GrowthValue.Conflict, grown);
                case Emotion.Focused: return 1f + 0.15f * Part(v, GrowthValue.Responsibility, grown);
                case Emotion.Bored: return 1f - 0.15f * Part(v, GrowthValue.Responsibility, grown);
                case Emotion.Guilty: return 1f + 0.5f * Part(v, GrowthValue.Empathy, grown); // comme Guilt
                case Emotion.Confident: return 1f + 0.1f * Part(v, GrowthValue.Manners, grown);
            }
            return 1f;
        }

        // La valeur la plus marquee, si elle l'est assez pour devenir un trait. -1 = aucune.
        public static int Strongest(IList<float> v)
        {
            int best = -1;
            for (int i = 0; i < Count; i++) if (Math.Abs(v[i]) >= Trait && (best < 0 || Math.Abs(v[i]) > Math.Abs(v[best]))) best = i;
            return best;
        }
    }

    public class QuestionView
    {
        public bool Teen, Toddler;
        public float Hour;                          // heure du jour
        public CrisisPhase Phase;
        public Emotion KidMood, ParentMood;
        public float Trust = 50f;
    }

    // Une reponse du parent. Le ton decide des chances qu'elle passe bien.
    public class Answer
    {
        public readonly FamilyTone Tone;
        public readonly GrowthMark Growth;
        public readonly float Trust, Resent, Worry, Tension;
        public readonly Emotion Kid;

        public Answer(FamilyTone tone, GrowthMark growth, float trust, float resent, float worry, float tension, Emotion kid)
        { Tone = tone; Growth = growth; Trust = trust; Resent = resent; Worry = worry; Tension = tension; Kid = kid; }
    }

    // Textes : KidAsk puis numero, KidAsk + numero + A/B/C pour les reponses, KidAskDone + numero + A/B/C pour la suite. %1 = l'enfant, %2 = le parent.
    public class Question
    {
        public int Id;
        public bool ForChild, ForTeen;              // ni l'un ni l'autre : bambin
        public Answer[] Answers;
    }

    public static class QuestionRules
    {
        public const int Memory = 5;                // questions recentes a ne pas reposer
        private static readonly List<Question> sAll = new List<Question>();

        private static GrowthMark G(float manners, float responsibility, float empathy, float control, float conflict) { return new GrowthMark(manners, responsibility, empathy, control, conflict); }

        private static void Add(int id, bool child, bool teen, params Answer[] answers)
        {
            Question q = new Question();
            q.Id = id; q.ForChild = child; q.ForTeen = teen; q.Answers = answers;
            sAll.Add(q);
        }

        // Ne pas changer les numeros : les questions recentes sont ecrites dans la sauvegarde.
        static QuestionRules()
        {
            const Emotion none = Emotion.Fine;
            const FamilyTone tender = FamilyTone.Tender, firm = FamilyTone.Firm, listen = FamilyTone.Listen, space = FamilyTone.Space;
            // ton, caractere (manieres, responsabilite, empathie, maitrise, conflits), confiance, rancoeur, inquietude du parent, tension, emotion de l'enfant
            // 1 : une soiree chez des amis
            Add(1, false, true, new Answer(space, G(0, -2, 0, -1, 0), 6, -4, 10, -6, Emotion.Energized), new Answer(firm, G(1, 6, 0, 1, 1), 3, 0, 3, -2, Emotion.Happy), new Answer(firm, G(0, 1, 0, 2, -3), -4, 8, -4, 8, Emotion.Angry));
            // 2 : un objet casse
            Add(2, true, true, new Answer(tender, G(1, 2, 3, 0, 2), 7, -3, 0, -3, Emotion.Happy), new Answer(listen, G(0, 6, 0, 1, 2), 3, 0, 0, -1, Emotion.Focused), new Answer(firm, G(2, 1, 0, 0, -4), -6, 7, 0, 5, Emotion.Sad));
            // 3 : un camarade que les autres embetent
            Add(3, true, true, new Answer(tender, G(1, 0, 7, 0, 1), 3, 0, 2, 0, Emotion.Confident), new Answer(listen, G(0, 4, 3, 0, 3), 3, 0, -1, 0, Emotion.Focused), new Answer(space, G(0, 0, -5, 2, -1), 0, 0, -2, 0, Emotion.Uncomfortable));
            // 4 : une dispute avec son meilleur ami
            Add(4, true, true, new Answer(listen, G(0, 0, 3, 0, 6), 3, 0, 0, -2, Emotion.Focused), new Answer(space, G(0, 0, 0, 6, 1), 2, 0, 0, -3, none), new Answer(tender, G(-1, 0, -3, -2, -5), 4, 0, 0, 1, Emotion.Confident));
            // 5 : un mot d'excuse pour des devoirs pas faits
            Add(5, true, true, new Answer(tender, G(0, -7, 0, 0, 0), 5, -2, 2, -2, Emotion.Happy), new Answer(listen, G(0, 4, 0, 2, 0), 4, 0, 0, 0, Emotion.Focused), new Answer(firm, G(1, 7, -1, 0, 0), -2, 5, 0, 3, Emotion.Tense));
            // 6 : une mauvaise note cachee
            Add(6, false, true, new Answer(listen, G(0, 1, 1, 1, 4), 7, -4, -3, -5, none), new Answer(firm, G(0, 6, 0, 0, -1), -1, 5, -2, 4, Emotion.Tense), new Answer(firm, G(0, 1, -3, -2, -3), -8, 9, 0, 8, Emotion.Sad));
            // 7 : "Tu ne comprends rien !"
            Add(7, false, true, new Answer(space, G(-1, 0, 1, 6, 3), 4, -4, 2, -8, Emotion.Embarrassed), new Answer(firm, G(7, 0, 0, 2, -1), 0, 4, 0, 2, Emotion.Tense), new Answer(firm, G(-3, 0, -2, -6, -6), -7, 10, 4, 10, Emotion.Angry));
            // 8 : la peur du noir
            Add(8, true, false, new Answer(tender, G(0, 0, 3, -2, 0), 7, -2, 0, 0, Emotion.Happy), new Answer(listen, G(0, 1, 0, 5, 1), 4, 0, 0, 0, Emotion.Confident), new Answer(firm, G(0, 2, -3, 1, 0), -6, 5, 0, 0, Emotion.Scared));
            // 9 : pourquoi on meurt
            Add(9, true, false, new Answer(listen, G(0, 1, 5, 1, 0), 6, 0, 0, 0, Emotion.Sad), new Answer(tender, G(0, 0, 3, 4, 0), 5, 0, 0, 0, none), new Answer(space, G(0, 0, -2, -2, -1), -4, 1, 3, 0, Emotion.Scared));
            // 10 : un cadeau qui ne plait pas
            Add(10, true, false, new Answer(firm, G(7, 0, 1, 1, -1), 0, 2, 0, 0, Emotion.Bored), new Answer(listen, G(3, 0, 3, 0, 4), 3, 0, 0, 0, Emotion.Confident), new Answer(space, G(-6, 0, -2, 0, 1), 3, 0, 0, 0, Emotion.Playful));
            // 11 : abandonner ce qu'on a commence
            Add(11, false, true, new Answer(firm, G(0, 7, 0, 2, -1), -2, 5, 0, 4, Emotion.Tense), new Answer(listen, G(0, 2, 0, 1, 4), 6, -3, 0, -4, none), new Answer(space, G(0, -5, 0, -1, 0), 4, -2, 3, -5, Emotion.Happy));
            // 12 : "Ca te fait plaisir de m'avoir ?"
            Add(12, true, true, new Answer(tender, G(0, 0, 3, 1, 0), 9, -6, 0, -5, Emotion.Happy), new Answer(listen, G(0, 2, 2, 1, 4), 7, -8, 0, -6, Emotion.Confident), new Answer(firm, G(0, 4, -3, 0, -2), -9, 9, 0, 6, Emotion.Sad));
            // 13 : le secret d'un ami en danger
            Add(13, false, true, new Answer(firm, G(0, 6, 3, 0, -1), 3, 1, -3, 0, Emotion.Tense), new Answer(listen, G(0, 2, 4, 0, 5), 4, 0, 3, 0, Emotion.Focused), new Answer(space, G(2, -4, -2, 0, 0), 1, 0, 8, 0, Emotion.Tense));
            // 14 : un achat trop cher
            Add(14, true, true, new Answer(tender, G(-2, -5, 0, -2, 0), 4, -2, 0, -2, Emotion.Happy), new Answer(listen, G(0, 6, 0, 2, 0), 2, 0, 0, 0, Emotion.Energized), new Answer(firm, G(0, 1, 0, 4, 0), -2, 4, 0, 3, Emotion.Angry));
            // 15 : la peur que ses parents se separent, apres une journee tendue
            Add(15, true, true, new Answer(tender, G(0, 0, 2, 2, 0), 5, -2, -2, -3, Emotion.Happy), new Answer(listen, G(0, 2, 4, 0, 5), 6, -2, 0, -2, none), new Answer(space, G(0, 0, -2, -1, -5), -6, 5, 5, 3, Emotion.Scared));
            // 16 : il s'assoit la, sans rien dire
            Add(16, false, true, new Answer(space, G(0, 0, 4, 3, 2), 9, -7, -4, -12, none), new Answer(listen, G(0, 0, 2, 0, 3), 3, 1, -3, -4, Emotion.Uncomfortable), new Answer(firm, G(1, 1, -4, 0, -4), -8, 8, 3, 8, Emotion.Sad));
            AddToddlers();
        }

        // ----- Bambins : ils ne demandent pas encore, c'est la situation qui pose la question -----

        private static void AddToddlers()
        {
            const Emotion none = Emotion.Fine;
            const FamilyTone tender = FamilyTone.Tender, firm = FamilyTone.Firm, listen = FamilyTone.Listen, space = FamilyTone.Space;
            // 101 : un gros caprice
            Add(101, false, false, new Answer(tender, G(0, 0, 3, 1, 0), 5, 0, -2, 0, none), new Answer(space, G(0, 1, 0, 6, 0), 2, 0, 0, 0, none), new Answer(firm, G(1, 0, -2, -5, -2), -5, 5, 2, 0, none));
            // 102 : il ne veut pas preter son jouet
            Add(102, false, false, new Answer(tender, G(2, 0, 6, 0, 1), 2, 0, 0, 0, none), new Answer(firm, G(1, 0, 1, 3, 5), 1, 1, 0, 0, none), new Answer(space, G(-4, 0, -3, 0, -2), 2, 0, 0, 0, none));
            // 103 : "Non !" a tout
            Add(103, false, false, new Answer(listen, G(0, 2, 0, 1, 5), 4, 0, 0, 0, none), new Answer(firm, G(4, 2, 0, 1, -2), -2, 3, 0, 0, none), new Answer(space, G(-3, -3, 0, -3, 0), 3, 0, 1, 0, none));
            // 104 : la puree par terre
            Add(104, false, false, new Answer(tender, G(4, 0, 1, 1, 0), 3, 0, 0, 0, none), new Answer(listen, G(1, 6, 0, 0, 0), 1, 0, 0, 0, none), new Answer(firm, G(2, 0, -2, -1, 0), -4, 4, 0, 0, none));
            // 105 : un dessin sur le mur
            Add(105, false, false, new Answer(listen, G(0, 6, 1, 0, 1), 3, 0, 0, 0, none), new Answer(tender, G(-2, -3, 1, 0, 0), 6, 0, 0, 0, none), new Answer(firm, G(3, 2, 0, 0, -2), -4, 4, 0, 0, none));
            // 106 : encore une histoire
            Add(106, false, false, new Answer(tender, G(0, -1, 4, -1, 0), 6, 0, 0, 0, none), new Answer(firm, G(1, 3, 0, 4, 0), 1, 0, -1, 0, none), new Answer(space, G(0, 1, -3, -1, 0), -5, 3, 1, 0, none));
            // 107 : il a mordu
            Add(107, false, false, new Answer(listen, G(1, 0, 6, 1, 3), 2, 0, 0, 0, none), new Answer(firm, G(2, 2, 0, 4, 0), 0, 1, 0, 0, none), new Answer(firm, G(0, 0, -4, -5, -3), -6, 6, 2, 0, none));
            // 108 : il veut faire tout seul
            Add(108, false, false, new Answer(space, G(0, 7, 0, 2, 0), 4, 0, 1, 0, none), new Answer(listen, G(1, 3, 1, 0, 2), 4, 0, 0, 0, none), new Answer(firm, G(0, -5, 0, -2, 0), -2, 2, 0, 0, none));
            // 109 : il voit son parent triste, et lui tend son doudou
            Add(109, false, false, new Answer(tender, G(1, 0, 7, 0, 1), 7, 0, -2, 0, none), new Answer(listen, G(0, 1, 5, 2, 3), 5, 0, 0, 0, none), new Answer(space, G(0, 0, -4, 0, -2), -3, 1, 2, 0, none));
            // 110 : il s'accroche au moment de partir
            Add(110, false, false, new Answer(listen, G(0, 1, 1, 4, 1), 6, 0, 0, 0, none), new Answer(tender, G(0, 0, 3, -2, 0), 4, 0, 2, 0, none), new Answer(space, G(0, 0, -1, -3, -1), -6, 3, 2, 0, none));
        }

        public static List<Question> All { get { return sAll; } }
        public static Question Of(int id) { return sAll.Find(delegate(Question q) { return q.Id == id; }); }

        public static bool Fits(Question q, QuestionView v)
        {
            if (v.Toddler ? q.ForTeen || q.ForChild : v.Teen ? !q.ForTeen : !q.ForChild) return false;
            bool quiet = v.Phase == CrisisPhase.Distance || v.Phase == CrisisPhase.Opening;
            switch (q.Id)
            {
                case 1: return v.Hour >= 9f && v.Hour < 20f && !quiet;
                case 7: return v.Phase == CrisisPhase.Revolt || v.Phase == CrisisPhase.Brewing || v.KidMood == Emotion.Angry;
                case 8: return v.Hour >= 19f;
                case 12: return v.Trust < 40f || v.Phase == CrisisPhase.Opening || v.KidMood == Emotion.Sad || v.KidMood == Emotion.Lonely || v.KidMood == Emotion.Guilty;
                case 15: return v.ParentMood == Emotion.Angry || v.ParentMood == Emotion.Sad || v.ParentMood == Emotion.Lonely || v.ParentMood == Emotion.Guilty;
                case 16: return quiet;
                case 106: return v.Hour >= 18f;
                case 109: return v.ParentMood == Emotion.Sad || v.ParentMood == Emotion.Lonely;
            }
            return !quiet; // replie sur lui-meme, il ne vient pas demander conseil
        }

        // Une question liee au moment passe avant les autres.
        public static List<Question> Find(QuestionView v, IList<int> recent)
        {
            List<Question> all = sAll.FindAll(delegate(Question q) { return Fits(q, v) && !recent.Contains(q.Id); });
            List<Question> apt = all.FindAll(delegate(Question q) { return q.Id == 7 || q.Id == 12 || q.Id == 15 || q.Id == 16 || q.Id == 109; });
            return apt.Count > 0 ? apt : all;
        }

        // Une bonne reponse mal recue apprend moitie moins, et froisse un peu.
        public static GrowthMark Learned(Answer a, bool well)
        {
            float[] by = new float[GrowthRules.Count];
            for (int i = 0; i < by.Length; i++) by[i] = well || a.Growth.By[i] < 0f ? a.Growth.By[i] : a.Growth.By[i] / 2f;
            return new GrowthMark(by[0], by[1], by[2], by[3], by[4]);
        }

        public static FamilyMark Felt(Answer a, bool well)
        {
            return well ? new FamilyMark(a.Trust, a.Resent, 0, Math.Max(0f, a.Trust / 3f), 0, a.Trust < 0f ? 3 : 0, a.Worry, a.Tension, a.Trust / 2f, a.Kid, Emotion.Fine)
                : new FamilyMark(Math.Min(-2f, a.Trust), Math.Max(4f, a.Resent + 3f), 0, 0, 2, 3, Math.Max(2f, a.Worry), Math.Max(3f, a.Tension + 3f), -2, Emotion.Tense, Emotion.Fine);
        }

        // Heures sans aucune question apres la derniere, pour une question tous les "days" jours environ : le hasard ajoute ensuite une demi-journee.
        public static float Gap(float days) { return Math.Max(2f, days * 24f - 12f); }
    }
}
