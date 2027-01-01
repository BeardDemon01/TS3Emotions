// Regles de la lettre retrouvee. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes. Textes : Letter + numero.
    // Talk, Confront, Hide : la lettre parle de celui qui la trouve. Comfort, Give, Secret : elle parle d'un autre.
    public enum LetterChoice { None = 0, Talk, Confront, Hide, Comfort, Give, Secret }

    // Celui qui vient de lire la lettre.
    public class LetterView
    {
        public bool Mine;               // elle lui est adressee
        public bool CanGive;            // il connait le destinataire
        public float Liking;            // envers l'auteur, -100 a 100
        public bool Kind, Hot, Mean, Shy, Angry;
    }

    // Ce que la suite change. Reader : celui qui agit ; Writer : l'auteur de la lettre.
    public class LetterMark
    {
        public Emotion Reader, Writer;  // Fine = rien
        public float Liking, Home, ReaderPressure, WriterPressure;
        public bool Forgives, Dispute;
        public LetterMark(Emotion reader, Emotion writer, float liking, float home) { Reader = reader; Writer = writer; Liking = liking; Home = home; }
    }

    public static class LetterRules
    {
        public const float FirstHours = 3f, LastHours = 72f;    // quand la lettre peut etre trouvee
        public const float Patience = 24f;                      // temps laisse pour croiser l'autre

        public static bool Findable(float written, float now) { return written > 0f && now - written >= FirstHours && now - written <= LastHours; }

        // Chances, en pour cent, a chaque moment libre d'un Sim de la maison. Une lettre en morceaux se remarque moins.
        public static float FindChance(float whole, bool torn, bool careless, bool neat)
        {
            return Math.Max(0f, Math.Min(100f, whole * (torn ? 0.5f : 1f) * (careless ? 2f : 1f) * (neat ? 0.5f : 1f)));
        }

        // Un Sim qui decide seul suit son caractere. roll : de 0 a 1.
        public static LetterChoice Decide(LetterView v, float roll)
        {
            float a, b, c;
            if (v.Mine)
            {
                a = 40f + v.Liking * 0.4f + (v.Kind ? 25f : 0f);
                b = 25f - v.Liking * 0.2f + (v.Hot ? 35f : 0f) + (v.Mean ? 25f : 0f) + (v.Angry ? 25f : 0f);
                c = 30f + (v.Shy ? 35f : 0f);
            }
            else
            {
                a = 35f + v.Liking * 0.4f + (v.Kind ? 25f : 0f);
                b = v.CanGive ? Math.Max(5f, 10f - v.Liking * 0.3f + (v.Mean ? 40f : 0f)) : 0f;
                c = 40f + (v.Shy ? 20f : 0f);
            }
            a = Math.Max(5f, a);
            if (v.Mine) b = Math.Max(5f, b);
            float at = roll * (a + b + c);
            if (at < a) return v.Mine ? LetterChoice.Talk : LetterChoice.Comfort;
            if (at < a + b) return v.Mine ? LetterChoice.Confront : LetterChoice.Give;
            return v.Mine ? LetterChoice.Hide : LetterChoice.Secret;
        }

        // Il faut aller voir quelqu'un ; les autres choix se font seul.
        public static bool NeedsTalk(LetterChoice c)
        {
            return c == LetterChoice.Talk || c == LetterChoice.Confront || c == LetterChoice.Comfort || c == LetterChoice.Give;
        }

        // Le moment n'est jamais venu : garder cela pour soi.
        public static LetterChoice GiveUp(LetterChoice c) { return c == LetterChoice.Talk || c == LetterChoice.Confront ? LetterChoice.Hide : LetterChoice.Secret; }

        // Chances que l'auteur le prenne bien.
        public static float Chance(LetterChoice c, LetterView v, bool writerAngry)
        {
            float p = c == LetterChoice.Confront ? 35f : c == LetterChoice.Comfort ? 65f : 55f;
            p += v.Liking * 0.35f + (v.Kind ? 10f : 0f) - (v.Hot ? 12f : 0f) - (v.Mean ? 20f : 0f) - (writerAngry ? 20f : 0f);
            return Math.Max(10f, Math.Min(95f, p));
        }

        public static LetterMark Mark(LetterChoice c, bool well)
        {
            LetterMark m;
            switch (c)
            {
                case LetterChoice.Talk:
                    m = well ? new LetterMark(Emotion.Relieved, Emotion.Relieved, 12f, 8f) : new LetterMark(Emotion.Sad, Emotion.Embarrassed, -6f, -5f);
                    m.Forgives = well; m.WriterPressure = well ? -25f : 0f;
                    return m;
                case LetterChoice.Confront:
                    m = well ? new LetterMark(Emotion.Relieved, Emotion.Guilty, -3f, 0f) : new LetterMark(Emotion.Angry, Emotion.Angry, -12f, -10f);
                    m.Dispute = !well;
                    return m;
                case LetterChoice.Hide:
                    m = new LetterMark(Emotion.Sad, Emotion.Fine, -4f, 0f);
                    m.ReaderPressure = 15f;
                    return m;
                case LetterChoice.Comfort:
                    m = well ? new LetterMark(Emotion.Fine, Emotion.Relieved, 8f, 4f) : new LetterMark(Emotion.Fine, Emotion.Embarrassed, -4f, 0f);
                    m.WriterPressure = well ? -20f : 0f;
                    return m;
                case LetterChoice.Give: return new LetterMark(Emotion.Fine, Emotion.Embarrassed, -10f, -3f);
                default:
                    m = new LetterMark(Emotion.Tense, Emotion.Fine, 0f, 0f);
                    m.ReaderPressure = 5f;
                    return m;
            }
        }
    }
}
