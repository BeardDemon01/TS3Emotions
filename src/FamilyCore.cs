// Regles des liens parent-enfant et de la crise d'adolescence. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes. Textes : Crisis + numero.
    public enum CrisisPhase { None = 0, Brewing, Revolt, Distance, Opening }

    // De meme. Textes : Style + numero, Raised + numero.
    public enum ParentStyle { Unknown = 0, Tender, Strict, Fair, Absent }

    // Sentiments meles. De 1 a 9 : l'enfant envers son parent ; de 11 a 19 : le parent envers son enfant. Textes : Mixed + numero.
    public enum MixedFeeling
    {
        None = 0, LoveAndResent, GuiltAndResent, Guilt, Missing, Torn, Bitter, Safe,
        WorryAndGuilt = 11, Worry, ParentGuilt, Hurt, Proud
    }

    public enum FamilyTone { Tender = 0, Firm, Listen, Space, Defy, Seek, Mend }

    // Tout ce que les regles regardent. Les jauges vont de 0 a 100.
    public class FamilyView
    {
        public bool Teen, Absent;
        public CrisisPhase Phase;
        public Emotion KidMood, ParentMood;     // Fine = serein
        public float Trust = 50f, Resent, Guilt;                            // de l'enfant envers le parent
        public float ParentTrust = 50f, ParentResent, ParentGuilt, Worry;   // du parent envers l'enfant
        public float Liking;                    // -100 a 100
    }

    // Ce qu'une interaction change, selon qu'elle se passe bien ou mal.
    public class FamilyMark
    {
        public float Trust, Resent, Guilt, ParentTrust, ParentResent, ParentGuilt, Worry, Tension, Liking;
        public Emotion Kid, Parent;             // Fine = rien

        public FamilyMark(float trust, float resent, float guilt, float parentTrust, float parentResent, float parentGuilt, float worry, float tension, float liking, Emotion kid, Emotion parent)
        {
            Trust = trust; Resent = resent; Guilt = guilt; ParentTrust = parentTrust; ParentResent = parentResent; ParentGuilt = parentGuilt;
            Worry = worry; Tension = tension; Liking = liking; Kid = kid; Parent = parent;
        }
    }

    // Textes : Fam + numero, FamGood + numero, FamBad + numero. %1 = celui qui agit, %2 = l'autre.
    public class FamilyRule
    {
        public int Id;
        public FamilyTone Tone;
        public bool FromParent, TeenOnly;
        public FamilyMark Good, Bad;
        public string[] Socials;                // gestes du jeu a essayer dans l'ordre
    }

    public static class FamilyRules
    {
        public const float Cooldown = 6f, PunishCooldown = 24f;
        public const int Encourage = 1, Listen = 2, Limit = 3, Punish = 4, Apologize = 5, Proud = 6, Leave = 7, Freedom = 8, Youth = 9, MendParent = 10,
            Confide = 21, Sorry = 22, Reproach = 23, TalkBack = 24, AskFreedom = 25, AskAttention = 26, Thank = 27, Lie = 28, LoveAnyway = 29, MendKid = 30,
            SlamDoor = 41, Sulk = 42, DreamAway = 43;

        private static readonly List<FamilyRule> sAll = new List<FamilyRule>();

        private static void Add(int id, FamilyTone tone, bool teen, FamilyMark good, FamilyMark bad, params string[] socials)
        {
            FamilyRule r = new FamilyRule();
            r.Id = id; r.Tone = tone; r.FromParent = id <= MendParent; r.TeenOnly = teen; r.Good = good; r.Bad = bad; r.Socials = socials;
            sAll.Add(r);
        }

        // Ne pas changer les numeros : une interaction en attente est ecrite dans la sauvegarde.
        static FamilyRules()
        {
            const Emotion none = Emotion.Fine;
            // Enfant : confiance, rancoeur, culpabilite | parent : confiance, blessure, culpabilite, inquietude | tension, relation | ce que chacun ressent
            Add(Encourage, FamilyTone.Tender, false, new FamilyMark(5, -3, 0, 2, 0, -2, -3, -4, 4, Emotion.Confident, Emotion.Happy), new FamilyMark(-1, 2, 2, 0, 3, 0, 3, 2, -1, Emotion.Embarrassed, none), "Cheer Up", "Compliment", "Chat");
            Add(Listen, FamilyTone.Listen, false, new FamilyMark(9, -10, -4, 3, -4, -5, -8, -10, 5, none, Emotion.Happy), new FamilyMark(0, 1, 2, 0, 2, 3, 5, 0, 0, Emotion.Uncomfortable, Emotion.Tense), "Chat");
            // Un cadre juste rassure, meme s'il agace. Mal recu, il laisse des traces des deux cotes.
            Add(Limit, FamilyTone.Firm, false, new FamilyMark(3, 2, 6, 3, 0, 0, -8, -5, 0, Emotion.Focused, Emotion.Confident), new FamilyMark(-4, 9, 0, -2, 4, 6, 4, 10, -5, Emotion.Angry, Emotion.Tense), "Chat");
            Add(Punish, FamilyTone.Firm, false, new FamilyMark(-2, 6, 12, 2, 0, 6, -4, 4, -4, Emotion.Embarrassed, Emotion.Tense), new FamilyMark(-8, 16, 0, -3, 5, 10, 6, 16, -9, Emotion.Angry, Emotion.Tense), "Punishment Scold", "Argue", "Chat");
            Add(Apologize, FamilyTone.Listen, false, new FamilyMark(10, -20, 3, 2, -3, -25, -4, -12, 7, Emotion.Happy, Emotion.Happy), new FamilyMark(2, -5, 2, 0, 4, -8, 4, -2, 0, Emotion.Tense, Emotion.Sad), "Apologize", "Chat");
            Add(Proud, FamilyTone.Tender, false, new FamilyMark(8, -6, 3, 4, -3, -4, -5, -6, 6, Emotion.Confident, Emotion.Happy), new FamilyMark(0, 3, 0, 0, 2, 0, 2, 1, 0, Emotion.Embarrassed, Emotion.Embarrassed), "Compliment", "Chat");
            Add(Leave, FamilyTone.Space, true, new FamilyMark(6, -5, 2, 2, 0, 0, 6, -12, 2, none, Emotion.Sad), new FamilyMark(-7, 6, 0, 0, 0, 6, 6, 4, -2, Emotion.Sad, Emotion.Tense), "Chat");
            Add(Freedom, FamilyTone.Space, true, new FamilyMark(10, -8, 2, 4, 0, -2, 8, -14, 5, Emotion.Energized, Emotion.Tense), new FamilyMark(0, 0, 4, -3, 2, 0, 12, -3, 0, Emotion.Bored, Emotion.Scared), "Chat");
            Add(Youth, FamilyTone.Tender, true, new FamilyMark(7, -4, 0, 2, -2, 0, -4, -6, 5, Emotion.Playful, Emotion.Playful), new FamilyMark(-1, 2, 0, 0, 3, 0, 0, 2, -2, Emotion.Bored, Emotion.Embarrassed), "Tell Dramatic Story", "Chat");
            Add(MendParent, FamilyTone.Mend, false, new FamilyMark(20, -35, -20, 15, -30, -30, -25, -60, 12, Emotion.Happy, Emotion.Happy), new FamilyMark(-2, 3, 5, 0, 8, 4, 5, 3, -2, Emotion.Tense, Emotion.Sad), "Friendly Hug", "Chat");

            Add(Confide, FamilyTone.Seek, false, new FamilyMark(8, -5, -6, 6, -5, -2, -12, -8, 6, none, Emotion.Happy), new FamilyMark(-7, 7, 0, 0, 0, 5, 6, 4, -3, Emotion.Sad, Emotion.Tense), "Reveal Secret", "Chat");
            Add(Sorry, FamilyTone.Seek, false, new FamilyMark(5, -4, -30, 9, -20, 0, -8, -10, 7, Emotion.Happy, Emotion.Happy), new FamilyMark(-4, 6, -8, 0, 0, 5, 0, 3, -2, Emotion.Sad, Emotion.Angry), "Apologize", "Chat");
            // Dire sa rancoeur la fait baisser, meme quand la discussion tourne mal ; la culpabilite vient apres.
            Add(Reproach, FamilyTone.Defy, false, new FamilyMark(7, -18, 4, 2, 2, 15, 4, -10, 2, Emotion.Confident, Emotion.Embarrassed), new FamilyMark(-5, -4, 10, -2, 10, 3, 6, 6, -7, Emotion.Angry, Emotion.Angry), "Argue", "Chat");
            Add(TalkBack, FamilyTone.Defy, true, new FamilyMark(0, -4, 10, -3, 8, 2, 4, -4, -4, Emotion.Confident, Emotion.Tense), new FamilyMark(-3, 5, 12, -6, 14, 0, 6, 8, -8, Emotion.Angry, Emotion.Angry), "Argue", "Chat");
            Add(AskFreedom, FamilyTone.Seek, true, new FamilyMark(9, -8, 0, 4, 0, 0, 7, -12, 4, Emotion.Energized, Emotion.Tense), new FamilyMark(-4, 8, 0, 0, 0, 4, 4, 8, -3, Emotion.Angry, none), "Chat");
            Add(AskAttention, FamilyTone.Seek, false, new FamilyMark(8, -8, 0, 2, 0, 6, -2, -6, 6, Emotion.Happy, Emotion.Happy), new FamilyMark(-7, 8, 0, 0, 0, 10, 2, 5, -2, Emotion.Sad, Emotion.Tense), "Chat");
            Add(Thank, FamilyTone.Seek, false, new FamilyMark(4, -4, -5, 6, -10, -10, -6, -5, 7, Emotion.Happy, Emotion.Happy), new FamilyMark(0, 1, 0, 1, -2, 0, 0, 0, 0, Emotion.Embarrassed, none), "Friendly Hug", "Chat");
            // Le mensonge passe, mais il pese ; decouvert, c'est la confiance du parent qui s'effondre.
            Add(Lie, FamilyTone.Defy, true, new FamilyMark(0, 0, 16, 1, 0, 0, -3, -2, 0, Emotion.Tense, none), new FamilyMark(-2, 3, 12, -18, 8, 0, 16, 6, -6, Emotion.Embarrassed, Emotion.Angry), "Chat");
            Add(LoveAnyway, FamilyTone.Seek, false, new FamilyMark(12, -14, -8, 6, -15, -6, -8, -14, 9, Emotion.Happy, Emotion.Sad), new FamilyMark(-3, 4, 0, 0, -3, 6, 2, 2, 1, Emotion.Embarrassed, Emotion.Embarrassed), "Friendly Hug", "Chat");
            Add(MendKid, FamilyTone.Mend, false, new FamilyMark(18, -35, -35, 16, -35, -20, -25, -60, 12, Emotion.Happy, Emotion.Happy), new FamilyMark(-5, 6, -5, 0, 2, 8, 4, 4, -2, Emotion.Sad, Emotion.Tense), "Friendly Hug", "Apologize", "Chat");
        }

        public static List<FamilyRule> All { get { return sAll; } }

        public static FamilyRule Of(int id) { return sAll.Find(delegate(FamilyRule r) { return r.Id == id; }); }

        public static bool IsDown(Emotion e)
        {
            return e == Emotion.Sad || e == Emotion.Angry || e == Emotion.Tense || e == Emotion.Scared || e == Emotion.Embarrassed || e == Emotion.Uncomfortable || e == Emotion.Bored || e == Emotion.Dazed
                || e == Emotion.Guilty || e == Emotion.Lonely;
        }

        // L'interaction a-t-elle un sens maintenant ? Le menu ne montre que celles-la.
        public static bool Fits(FamilyRule r, FamilyView v)
        {
            if (r.TeenOnly && !v.Teen) return false;
            bool crisis = v.Phase != CrisisPhase.None, down = IsDown(v.KidMood);
            switch (r.Id)
            {
                case Encourage: return v.Phase != CrisisPhase.Revolt;
                case Listen: return crisis || down || v.Resent >= 15f || v.Guilt >= 25f;
                case Limit: return crisis || v.KidMood == Emotion.Angry || v.Worry >= 15f || v.ParentResent >= 10f;
                case Punish: return v.Phase == CrisisPhase.Revolt || v.ParentResent >= 15f || v.ParentTrust < 35f;
                case Apologize: return v.ParentGuilt >= 10f || v.Resent >= 25f;
                case Proud: return !crisis && v.KidMood != Emotion.Fine && !down || v.ParentTrust >= 65f;
                case Leave: return v.Phase == CrisisPhase.Revolt || v.Phase == CrisisPhase.Distance;
                case Freedom: return v.ParentTrust >= 40f;
                case Youth: return v.Phase != CrisisPhase.Revolt;
                case MendParent:
                case MendKid: return CanMend(v);
                case Confide: return (down || v.Guilt >= 30f) && v.Trust >= 30f && v.Phase != CrisisPhase.Revolt;
                case Sorry: return v.Guilt >= 10f;
                case Reproach: return v.Resent >= 20f;
                case TalkBack: return v.Phase == CrisisPhase.Brewing || v.Phase == CrisisPhase.Revolt || v.KidMood == Emotion.Angry;
                case AskFreedom: return true;
                case AskAttention: return v.Absent || v.Trust < 40f || v.KidMood == Emotion.Sad || v.KidMood == Emotion.Lonely || v.KidMood == Emotion.Bored;
                case Thank: return v.Trust >= 55f && v.Resent < 30f;
                case Lie: return crisis || v.ParentTrust < 45f;
                case LoveAnyway: return v.Resent >= 25f && v.Liking >= 30f;
            }
            return false;
        }

        // Une reconciliation se prepare : au plus fort de la crise, il est trop tot.
        public static bool CanMend(FamilyView v)
        {
            if (v.Phase == CrisisPhase.Opening) return true;
            return v.Phase == CrisisPhase.None && (v.Resent >= 35f || v.ParentResent >= 35f);
        }

        // Chances que l'autre le prenne bien. nature : son caractere, en points.
        public static float Chance(FamilyRule r, FamilyView v, float nature)
        {
            Emotion mine = r.FromParent ? v.ParentMood : v.KidMood, other = r.FromParent ? v.KidMood : v.ParentMood;
            float trust = r.FromParent ? v.Trust : v.ParentTrust, grudge = r.FromParent ? v.Resent : v.ParentResent;
            float c = r.Tone == FamilyTone.Firm ? 52f : r.Tone == FamilyTone.Defy ? 42f : 62f;
            c += (trust - 50f) * 0.45f - grudge * 0.25f + nature;
            switch (other)
            {
                case Emotion.Happy:
                case Emotion.Proud:
                case Emotion.Relieved:
                case Emotion.Playful: c += 10f; break;
                case Emotion.Angry: c -= r.Tone == FamilyTone.Firm || r.Tone == FamilyTone.Defy ? 25f : 12f; break;
                case Emotion.Tense: c -= 10f; break;
                case Emotion.Sad:
                case Emotion.Lonely:
                case Emotion.Guilty:
                case Emotion.Scared:
                    // Triste, on a besoin de quelqu'un : ni d'une lecon, ni qu'on nous laisse seul.
                    c += r.Tone == FamilyTone.Tender || r.Tone == FamilyTone.Listen || r.Tone == FamilyTone.Mend ? 12f : r.Tone == FamilyTone.Space ? -30f : -15f;
                    break;
            }
            // Le ton compte autant que les mots.
            if (mine == Emotion.Angry) c -= 20f; else if (mine == Emotion.Tense) c -= 10f; else if (mine == Emotion.Happy || mine == Emotion.Confident) c += 5f;
            if (r.FromParent) switch (v.Phase)
            {
                case CrisisPhase.Revolt: c += r.Tone == FamilyTone.Space ? 15f : r.Tone == FamilyTone.Listen ? -5f : -18f; break;
                case CrisisPhase.Distance: c += r.Tone == FamilyTone.Space ? 20f : r.Tone == FamilyTone.Firm ? -12f : -5f; break;
                case CrisisPhase.Opening: c += r.Tone == FamilyTone.Firm ? -5f : 18f; break;
            }
            else if (v.Phase == CrisisPhase.Opening && r.Tone != FamilyTone.Defy) c += 15f;
            return Math.Max(10f, Math.Min(95f, c));
        }

        // ----- Sentiments meles -----

        public static MixedFeeling KidFeels(FamilyView v)
        {
            if (v.Guilt >= 30f && v.Resent >= 30f) return MixedFeeling.GuiltAndResent;
            if (v.Resent >= 30f && v.Liking >= 30f) return MixedFeeling.LoveAndResent;
            if (v.Resent >= 50f) return MixedFeeling.Bitter;
            if (v.Guilt >= 30f) return MixedFeeling.Guilt;
            if (v.Phase != CrisisPhase.None && v.Trust >= 50f) return MixedFeeling.Torn;
            if (v.Absent && v.Trust < 50f) return MixedFeeling.Missing;
            return v.Trust >= 75f && v.Resent < 20f ? MixedFeeling.Safe : MixedFeeling.None;
        }

        public static MixedFeeling ParentFeels(FamilyView v)
        {
            if (v.Worry >= 30f && v.ParentGuilt >= 30f) return MixedFeeling.WorryAndGuilt;
            if (v.ParentResent >= 30f) return MixedFeeling.Hurt;
            if (v.Worry >= 35f) return MixedFeeling.Worry;
            if (v.ParentGuilt >= 30f) return MixedFeeling.ParentGuilt;
            return v.ParentTrust >= 75f && v.Worry < 20f ? MixedFeeling.Proud : MixedFeeling.None;
        }

        // Les deux emotions d'un sentiment mele : la seconde est assez forte pour paraitre a cote de la premiere.
        public static void Emotions(MixedFeeling m, out Emotion first, out Emotion second)
        {
            first = second = Emotion.Fine;
            switch (m)
            {
                case MixedFeeling.LoveAndResent: first = Emotion.Angry; second = Emotion.Sad; break;
                case MixedFeeling.GuiltAndResent: first = Emotion.Embarrassed; second = Emotion.Angry; break;
                case MixedFeeling.Guilt: first = Emotion.Embarrassed; second = Emotion.Sad; break;
                case MixedFeeling.Missing: first = Emotion.Sad; break;
                case MixedFeeling.Torn: first = Emotion.Tense; second = Emotion.Sad; break;
                case MixedFeeling.Bitter: first = Emotion.Angry; break;
                case MixedFeeling.Safe: first = Emotion.Confident; break;
                case MixedFeeling.WorryAndGuilt: first = Emotion.Tense; second = Emotion.Sad; break;
                case MixedFeeling.Worry: first = Emotion.Tense; break;
                case MixedFeeling.ParentGuilt: first = Emotion.Sad; second = Emotion.Embarrassed; break;
                case MixedFeeling.Hurt: first = Emotion.Sad; second = Emotion.Tense; break;
                case MixedFeeling.Proud: first = Emotion.Happy; break;
            }
        }

        // ----- Crise -----

        // Chances par jour, en %. strict et absent : facon d'elever ; nature : caractere de l'ado, en points.
        public static float CrisisChance(float start, float trust, float resent, ParentStyle style, float nature)
        {
            if (start <= 0f) return 0f;
            float c = start + resent * 0.4f - (trust - 50f) * 0.2f + nature;
            if (style == ParentStyle.Strict || style == ParentStyle.Absent) c += 8f; else if (style == ParentStyle.Fair) c -= 6f;
            return Math.Max(2f, Math.Min(80f, c));
        }

        // Une fois par jour. days : jours dans cette etape ; total : depuis le debut. None = la crise s'eteint.
        public static CrisisPhase Next(CrisisPhase phase, float days, float total, float tension)
        {
            switch (phase)
            {
                case CrisisPhase.Brewing:
                    if (tension < 25f) return CrisisPhase.None;     // desamorcee avant d'eclater
                    return days >= 0.9f ? CrisisPhase.Revolt : phase;
                case CrisisPhase.Revolt:
                    return days >= (tension >= 75f ? 3.9f : 1.9f) || tension < 30f ? CrisisPhase.Distance : phase;
                case CrisisPhase.Distance:
                    return days >= (tension >= 60f ? 2.9f : 1.9f) || tension < 20f ? CrisisPhase.Opening : phase;
                case CrisisPhase.Opening:
                    if (tension >= 70f && total < 9f) return CrisisPhase.Revolt;
                    return days >= 2.9f ? CrisisPhase.None : phase;
            }
            return CrisisPhase.None;
        }

        // L'humeur d'un ado en crise change toutes les six heures, toujours la meme pour un meme moment.
        public static Emotion Swing(CrisisPhase phase, ulong id, float hour)
        {
            Emotion[] moods;
            switch (phase)
            {
                case CrisisPhase.Brewing: moods = new Emotion[] { Emotion.Tense, Emotion.Bored }; break;
                case CrisisPhase.Revolt: moods = new Emotion[] { Emotion.Angry, Emotion.Tense, Emotion.Angry, Emotion.Energized, Emotion.Sad }; break;
                case CrisisPhase.Distance: moods = new Emotion[] { Emotion.Sad, Emotion.Bored, Emotion.Uncomfortable }; break;
                case CrisisPhase.Opening: moods = new Emotion[] { Emotion.Sad, Emotion.Embarrassed }; break;
                default: return Emotion.Fine;
            }
            return moods[(int)(EmotionResolver.Mix(id, (ulong)Math.Max(0f, hour / 6f)) % (ulong)moods.Length)];
        }

        public static float SwingWeight(CrisisPhase phase) { return phase == CrisisPhase.Revolt ? 1.7f : phase == CrisisPhase.Distance ? 1.4f : 1.1f; }

        public static bool AloneFits(int id, CrisisPhase phase)
        {
            switch (id)
            {
                case SlamDoor: return phase == CrisisPhase.Revolt;
                case Sulk: return phase != CrisisPhase.None && phase != CrisisPhase.Opening;
                case DreamAway: return phase != CrisisPhase.None && phase != CrisisPhase.Revolt;
            }
            return false;
        }

        // ----- Education -----

        public static ParentStyle StyleOf(float tender, float strict, float listen, bool absent)
        {
            if (absent) return ParentStyle.Absent;
            float total = tender + strict + listen;
            if (total < 2.5f) return ParentStyle.Unknown;
            if (strict >= total * 0.6f) return ParentStyle.Strict;
            return strict < total * 0.15f && tender > listen * 1.5f ? ParentStyle.Tender : ParentStyle.Fair;
        }

        // Ce qu'il en reste a l'age adulte : certaines emotions sont un peu plus fortes, d'autres un peu moins.
        public static float Trace(ParentStyle raised, Emotion e)
        {
            switch (raised)
            {
                case ParentStyle.Tender: return e == Emotion.Confident ? 1.15f : e == Emotion.Happy ? 1.1f : e == Emotion.Sad ? 0.9f : 1f;
                case ParentStyle.Strict: return e == Emotion.Focused || e == Emotion.Tense ? 1.15f : e == Emotion.Playful ? 0.9f : 1f;
                case ParentStyle.Fair: return e == Emotion.Confident ? 1.1f : e == Emotion.Tense || e == Emotion.Scared ? 0.85f : 1f;
                case ParentStyle.Absent: return e == Emotion.Sad ? 1.15f : e == Emotion.Confident ? 0.9f : 1f;
            }
            return 1f;
        }

        public static float Clamp(float value) { return Math.Max(0f, Math.Min(100f, value)); }
    }
}
