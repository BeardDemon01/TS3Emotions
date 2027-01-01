// Calcul des emotions. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : ces valeurs sont ecrites dans les sauvegardes.
    public enum Emotion
    {
        Fine = 0, Happy, Confident, Energized, Flirty, Focused, Inspired, Playful,
        Angry, Bored, Dazed, Embarrassed, Sad, Scared, Tense, Uncomfortable,
        // Reservees aux adultes (jeune adulte et plus) : voir Intimacy.Adult.
        Desire = 16, InLove, Jealous, Craving, Fulfilled,
        // De nouveau pour tous.
        Proud = 21, Nostalgic, Curious, Relieved, Guilty, Lonely
    }

    // Une emotion fournie par un autre mod. Elle se comporte comme une des emotions ci-dessus.
    public class CustomEmotion
    {
        public string Key;            // nom unique, par exemple MonPseudo_Nostalgique
        public Emotion Id, Like;
        public bool HasColor;
        public uint Color;            // 0xFFRRVVBB
        public string Icon;           // debut du nom des images ; null = celles de Like
        public string Effect, Art;    // null = ceux de Like
        public string[] Names;        // niveaux 1 a 3 au masculin, puis 1 a 3 au feminin
        public ulong[] SkillsUp, SkillsDown; // null = competences de Like

        // "a|b|c" ou "a|b|c|d|e|f". Renvoie null si ce n'est ni l'un ni l'autre.
        public static string[] ParseNames(string text)
        {
            string[] p = text == null ? new string[0] : text.Split('|');
            if (p.Length != 3 && p.Length != 6) return null;
            string[] names = new string[6];
            for (int i = 0; i < 6; i++)
            {
                names[i] = p[i % p.Length].Trim();
                if (names[i].Length == 0) return null;
            }
            return names;
        }
    }

    // Emotions du mod et des autres mods. Le numero d'une emotion ajoutee est ecrit dans les sauvegardes : il depend seulement
    // de son nom et de Like. Il contient Like, donc il garde un sens quand l'autre mod a ete retire.
    public static class Emotions
    {
        private const int kCustomBit = 0x40000000;
        private static readonly List<CustomEmotion> sCustom = new List<CustomEmotion>();
        private static readonly Dictionary<int, int> sSlots = new Dictionary<int, int>();

        public static void Clear() { sCustom.Clear(); sSlots.Clear(); }

        public static int CustomCount { get { return sCustom.Count; } }

        // Ne plus changer ce calcul : les sauvegardes en dependent.
        public static Emotion IdOf(string key, Emotion like)
        {
            uint h = 2166136261;
            unchecked
            {
                foreach (char c in key.ToLowerInvariant()) h = (h ^ c) * 16777619;
                h ^= h >> 15;
            }
            return (Emotion)(kCustomBit | (int)((h & 0x1FFFFFF) << 5) | (int)like);
        }

        public static string CheckKey(string key)
        {
            if (key == null || key.IndexOf('_') <= 0) return "the key needs an underscore, like MyName_Nostalgic";
            foreach (char k in key) if (k != '_' && (k < '0' || k > '9') && (k < 'a' || k > 'z') && (k < 'A' || k > 'Z')) return "letters, digits and underscores only";
            return null;
        }

        // Renvoie null, ou ce qui ne va pas (en anglais, pour les moddeurs).
        public static string Register(CustomEmotion c)
        {
            string problem = CheckKey(c.Key);
            if (problem != null) return problem;
            if ((int)c.Like <= 0 || (int)c.Like >= EmotionResolver.Count) return "Like must be one of the mod's own emotions, except Fine";
            if (c.Names == null) return "Name needs 3 or 6 texts separated by |";
            c.Id = IdOf(c.Key, c.Like);
            Emotion other;
            if (TryFind(c.Key, out other)) return "already defined by another table";
            if (sSlots.ContainsKey((int)c.Id)) return "same number as " + Find(c.Id).Key + ", choose another key";
            sSlots[(int)c.Id] = EmotionResolver.Count + sCustom.Count;
            sCustom.Add(c);
            return null;
        }

        public static bool TryFind(string key, out Emotion e)
        {
            foreach (CustomEmotion c in sCustom)
            {
                if (string.Compare(c.Key, key, StringComparison.OrdinalIgnoreCase) == 0) { e = c.Id; return true; }
            }
            e = Emotion.Fine;
            return false;
        }

        // null pour une emotion du mod, ou dont le mod a ete retire.
        public static CustomEmotion Find(Emotion e)
        {
            int slot;
            return sSlots.TryGetValue((int)e, out slot) ? sCustom[slot - EmotionResolver.Count] : null;
        }

        // L'emotion du mod qui sert de modele. Toujours une du mod, meme si l'autre mod a ete retire.
        public static Emotion Base(Emotion e)
        {
            int i = (int)e;
            if (i >= kCustomBit) i &= 31;
            return i > 0 && i < EmotionResolver.Count ? (Emotion)i : Emotion.Fine;
        }

        // e si elle existe dans cette partie, sinon son modele.
        public static Emotion Known(Emotion e) { return sSlots.ContainsKey((int)e) ? e : Base(e); }

        public static bool IsAdult(Emotion e) { int i = (int)Base(e); return i >= EmotionResolver.FirstAdult && i <= EmotionResolver.LastAdult; }

        // Rang dans les tableaux de calcul : 0 a Count - 1 pour le mod, puis les emotions ajoutees.
        public static int Slots { get { return EmotionResolver.Count + sCustom.Count; } }

        public static int SlotOf(Emotion e)
        {
            int slot;
            return sSlots.TryGetValue((int)e, out slot) ? slot : (int)Base(e);
        }

        public static Emotion AtSlot(int slot) { return slot < EmotionResolver.Count ? (Emotion)slot : sCustom[slot - EmotionResolver.Count].Id; }
    }

    public class Contribution
    {
        public string Label;
        public Emotion Emotion;
        public float Weight;
        public bool Comfort;   // petit confort (decor, repas...) : plafonne

        public Contribution() { }
        public Contribution(string label, Emotion emotion, float weight, bool comfort)
        {
            Label = label; Emotion = emotion; Weight = weight; Comfort = comfort;
        }
    }

    // Rythme choisi par le joueur. Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes, 0 = rythme d'origine.
    public enum Pace { Normal = 0, Slow, Fast, Immediate }

    public class ResolverSettings
    {
        public float Stacking = 0.6f;        // chaque moodlet de plus sur la meme emotion compte moins
        public float ComfortCap = 0.9f;      // sous Level1 : le confort seul laisse le Sim serein, il renforce seulement une vraie joie
        public float SwitchMargin = 1.25f;   // une nouvelle emotion doit etre 25 % plus forte
        public float HalfLifeHours = 1.5f;   // une emotion s'attenue au lieu de disparaitre d'un coup
        public float SpecificOverHappy = 0.6f;
        public float SecondaryRatio = 0.6f;  // seuil des emotions melangees
        public float Level1 = 1f;
        public float Level2 = 3f;
        public float Level3 = 6f;

        // Se combine avec les valeurs du fichier XML. Immediate : rien ne reste d'une emotion dont la cause a disparu.
        public void Apply(Pace pace)
        {
            float life = 1f, margin = 1f;
            switch (pace)
            {
                case Pace.Slow: life = 2f; margin = 2f; break;
                case Pace.Fast: life = 1f / 3f; margin = 0.5f; break;
                case Pace.Immediate: life = 0f; margin = 0f; break;
            }
            HalfLifeHours *= life;
            SwitchMargin = 1f + (SwitchMargin - 1f) * margin;
        }

        // Propre a chaque Sim, en plus du rythme : 1 = duree ordinaire, 0.5 = emotions deux fois plus courtes et plus vite remplacees.
        public void Personal(float factor)
        {
            factor = Math.Max(0.4f, Math.Min(2.5f, factor));
            HalfLifeHours *= factor;
            SwitchMargin = 1f + (SwitchMargin - 1f) * factor;
        }
    }

    public class EmotionResult
    {
        public Emotion Primary = Emotion.Fine;
        public int Level;
        public float Score;
        public Emotion Secondary = Emotion.Fine;
        public string Cause = "";
        public bool Lingering;   // la cause a disparu, l'emotion retombe
    }

    public static class EmotionResolver
    {
        public const int Count = 27;            // 32 au plus : 5 bits dans le numero des emotions ajoutees
        public const int FirstAdult = 16, LastAdult = 20;

        public static int LevelOf(float score, ResolverSettings s)
        {
            if (score >= s.Level3) return 3;
            if (score >= s.Level2) return 2;
            return score >= s.Level1 ? 1 : 0;
        }

        private static int ByWeight(Contribution a, Contribution b)
        {
            return b.Weight.CompareTo(a.Weight);
        }

        // Les memes tableaux d'un calcul a l'autre : Emotions.Slots ne bouge qu'a l'ajout d'une emotion.
        private static float[] sScores = new float[0], sComfort = new float[0], sFactor = new float[0];
        private static string[] sCauses = new string[0];

        // Renvoie un tableau partage, ecrit au prochain appel : a lire tout de suite, comme le fait Resolve.
        public static float[] Scores(List<Contribution> input, ResolverSettings s, string[] causes)
        {
            input.Sort(ByWeight);   // en place : apres le calcul, personne ne depend de l'ordre de la liste

            int count = Emotions.Slots;
            if (sScores.Length < count)
            {
                sScores = new float[count]; sComfort = new float[count]; sFactor = new float[count]; sCauses = new string[count];
            }
            for (int i = 0; i < count; i++) { sScores[i] = 0f; sComfort[i] = 0f; sFactor[i] = 1f; sCauses[i] = null; }

            foreach (Contribution c in input)
            {
                int e = Emotions.SlotOf(c.Emotion);
                if (e <= 0 || c.Weight <= 0f) continue;
                if (sCauses[e] == null) sCauses[e] = c.Label;
                if (c.Comfort) sComfort[e] += c.Weight * sFactor[e];
                else sScores[e] += c.Weight * sFactor[e];
                sFactor[e] *= s.Stacking;
            }
            for (int i = 0; i < count; i++) sScores[i] += Math.Min(sComfort[i], s.ComfortCap);

            if (causes != null) for (int i = 0; i < count && i < causes.Length; i++) causes[i] = sCauses[i];
            return sScores;
        }

        // Apaise une emotion. Tant que sa cause est la (input), elle ne perd qu'un niveau : un deuil ne s'efface pas d'un geste.
        public static void Calm(List<Contribution> input, Emotion e, float factor, ResolverSettings s)
        {
            // Seule l'emotion apaisee compte : ni copie de la liste, ni tableau des causes.
            input.Sort(ByWeight);   // les contributions les plus fortes d'abord, comme le fait Scores
            int slot = Emotions.SlotOf(e);
            float score = 0f, comfort = 0f, stacking = 1f;
            foreach (Contribution c in input)
            {
                if (Emotions.SlotOf(c.Emotion) != slot || c.Weight <= 0f) continue;
                if (c.Comfort) comfort += c.Weight * stacking;
                else score += c.Weight * stacking;
                stacking *= s.Stacking;
            }
            float raw = score + Math.Min(comfort, s.ComfortCap);
            if (raw <= 0f) return;
            int level = LevelOf(raw, s);
            float floor = level == 3 ? s.Level2 : level == 2 ? s.Level1 : 0f;
            // Un rien au-dessus du seuil : les arrondis ne doivent pas couter un niveau de plus.
            float kept = Math.Min(1f, Math.Max(factor, floor * 1.001f / raw));
            foreach (Contribution c in input) if (c.Emotion == e) c.Weight *= kept;
        }

        public static EmotionResult Resolve(List<Contribution> input, Emotion previous,
            float previousScore, float hoursSinceUpdate, ResolverSettings s)
        {
            int count = Emotions.Slots;
            float[] scores = Scores(input, s, null);
            EmotionResult r = new EmotionResult();

            // Inertie : l'emotion en cours garde un reste qui decroit.
            int prev = Emotions.SlotOf(previous);
            if (prev > 0)
            {
                float hours = Math.Max(0f, hoursSinceUpdate);
                float rest = s.HalfLifeHours <= 0f ? 0f : previousScore * (float)Math.Pow(0.5, hours / s.HalfLifeHours);
                if (rest > scores[prev])
                {
                    scores[prev] = rest;
                    r.Lingering = true;
                }
            }

            int best = 0;
            for (int i = 2; i < count; i++)
            {
                if (scores[i] >= s.Level1 && scores[i] > scores[best]) best = i;
            }

            // La joie generale ne doit pas ecraser une emotion precise.
            float happy = scores[(int)Emotion.Happy];
            if (happy >= s.Level1 && (best == 0 || scores[best] < happy * s.SpecificOverHappy))
            {
                best = (int)Emotion.Happy;
            }

            if (prev > 0 && best != prev && scores[prev] >= s.Level1
                && scores[best] < scores[prev] * s.SwitchMargin)
            {
                best = prev;
            }

            if (best != prev) r.Lingering = false;
            r.Primary = Emotions.AtSlot(best);
            r.Score = scores[best];
            r.Level = best == 0 ? 0 : LevelOf(r.Score, s);
            r.Cause = sCauses[best] == null ? "" : sCauses[best];

            int second = 0;
            for (int i = 1; i < count; i++)
            {
                if (i == best || scores[i] < s.Level1) continue;
                if (scores[i] >= r.Score * s.SecondaryRatio && (second == 0 || scores[i] > scores[second])) second = i;
            }
            if (best != 0) r.Secondary = Emotions.AtSlot(second);
            return r;
        }

        // Ce que ressent quelqu'un au contact de cette emotion. Fine = ne se transmet pas.
        public static Emotion Caught(Emotion source)
        {
            switch (Emotions.Base(source))
            {
                case Emotion.Angry:
                case Emotion.Jealous: return Emotion.Tense;
                case Emotion.InLove:
                case Emotion.Proud:
                case Emotion.Fulfilled: return Emotion.Happy;
                case Emotion.Curious:
                case Emotion.Happy:
                case Emotion.Playful:
                case Emotion.Energized:
                case Emotion.Sad:
                case Emotion.Tense:
                case Emotion.Scared: return source;
            }
            return Emotion.Fine;
        }

        // liking : de -100 a 100. On partage la joie de ses amis, et la tristesse des seuls proches.
        public static float ContagionWeight(Emotion source, int level, float liking)
        {
            if (level < 2) return 0f;
            source = Emotions.Base(source);
            float w = level >= 3 ? 1.5f : 0.9f;
            float friend = Math.Max(0f, liking) / 100f;
            if (source == Emotion.Angry || source == Emotion.Jealous || source == Emotion.Tense || source == Emotion.Scared) return w;
            if (source == Emotion.Sad) return w * friend * 1.3f;
            return liking < 0f ? w * 0.2f : w * (0.6f + 0.6f * friend);
        }

        // ----- Deviner l'emotion d'un autre -----

        // Chance de voir juste, de 0.15 (inconnu) a 1 (meilleur ami).
        public static float GuessAccuracy(bool known, float liking, bool observant, bool open, bool secretive, float pressure)
        {
            float a = 0.15f;
            if (known) a = 0.3f + 0.7f * Math.Max(0f, liking) / 100f;
            if (observant) a += 0.2f;
            if (open) a += 0.15f;
            if (secretive) a -= 0.15f;
            a -= 0.25f * Math.Max(0f, Math.Min(100f, pressure)) / 100f; // il fait bonne figure
            return Math.Max(0.1f, Math.Min(1f, a));
        }

        // Ce avec quoi on confond le plus souvent chaque emotion.
        private static readonly Emotion[][] sConfused = new Emotion[][]
        {
            new Emotion[] { Emotion.Bored, Emotion.Focused, Emotion.Happy },
            new Emotion[] { Emotion.Playful, Emotion.Confident, Emotion.Fine },
            new Emotion[] { Emotion.Happy, Emotion.Flirty, Emotion.Energized },
            new Emotion[] { Emotion.Playful, Emotion.Tense, Emotion.Happy },
            new Emotion[] { Emotion.Playful, Emotion.Happy, Emotion.Embarrassed },
            new Emotion[] { Emotion.Bored, Emotion.Tense, Emotion.Fine },
            new Emotion[] { Emotion.Focused, Emotion.Happy, Emotion.Energized },
            new Emotion[] { Emotion.Happy, Emotion.Energized, Emotion.Flirty },
            new Emotion[] { Emotion.Tense, Emotion.Sad, Emotion.Uncomfortable },
            new Emotion[] { Emotion.Sad, Emotion.Fine, Emotion.Focused },
            new Emotion[] { Emotion.Bored, Emotion.Uncomfortable, Emotion.Sad },
            new Emotion[] { Emotion.Tense, Emotion.Flirty, Emotion.Scared },
            new Emotion[] { Emotion.Bored, Emotion.Tense, Emotion.Uncomfortable },
            new Emotion[] { Emotion.Tense, Emotion.Embarrassed, Emotion.Uncomfortable },
            new Emotion[] { Emotion.Angry, Emotion.Uncomfortable, Emotion.Focused },
            new Emotion[] { Emotion.Tense, Emotion.Sad, Emotion.Bored },
            new Emotion[] { Emotion.Flirty, Emotion.Playful, Emotion.Embarrassed },
            new Emotion[] { Emotion.Happy, Emotion.Flirty, Emotion.Inspired },
            new Emotion[] { Emotion.Angry, Emotion.Tense, Emotion.Sad },
            new Emotion[] { Emotion.Bored, Emotion.Tense, Emotion.Sad },
            new Emotion[] { Emotion.Happy, Emotion.Confident, Emotion.Playful },
            new Emotion[] { Emotion.Confident, Emotion.Happy, Emotion.Playful },
            new Emotion[] { Emotion.Sad, Emotion.Bored, Emotion.Inspired },
            new Emotion[] { Emotion.Focused, Emotion.Inspired, Emotion.Playful },
            new Emotion[] { Emotion.Happy, Emotion.Fine, Emotion.Playful },
            new Emotion[] { Emotion.Embarrassed, Emotion.Tense, Emotion.Sad },
            new Emotion[] { Emotion.Sad, Emotion.Bored, Emotion.Fine }
        };

        // Meme Sim, meme emotion, meme demi-journee : meme impression. Recliquer ne sert a rien.
        public static Emotion Guess(Emotion actual, float accuracy, ulong viewer, ulong target, int period)
        {
            if (accuracy >= 0.95f) return actual;
            ulong h = 14695981039346656037UL;
            unchecked
            {
                foreach (ulong v in new ulong[] { viewer, target, (ulong)(int)actual, (ulong)(uint)period })
                {
                    h = (h ^ v) * 1099511628211UL;
                    h ^= h >> 29;
                }
                h *= 0xBF58476D1CE4E5B9UL;
                h ^= h >> 32;
            }
            if ((h % 10000UL) / 10000f < accuracy) return actual;
            Emotion[] wrong = sConfused[(int)Emotions.Base(actual)];
            return wrong[(int)((h / 10000UL) % (ulong)wrong.Length)];
        }

        // ----- Desir, attirance et jalousie (adultes) -----

        // La version "tout public" d'une emotion d'adulte. Fine = rien.
        public static Emotion Public(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Desire:
                case Emotion.InLove: return Emotion.Flirty;
                case Emotion.Jealous: return Emotion.Angry;
                case Emotion.Craving: return Emotion.Fine;
                case Emotion.Fulfilled: return Emotion.Happy;
            }
            return e;
        }

        // Ce qu'un Sim trop jeune peut ressentir : chez un enfant, rien de romantique non plus.
        public static Emotion Young(Emotion e, bool child)
        {
            e = Public(e);
            return child && Emotions.Base(e) == Emotion.Flirty ? Emotion.Happy : e;
        }

        // Nombre stable tire de deux identifiants : les gouts d'un Sim ne changent jamais.
        public static uint Mix(ulong a, ulong b)
        {
            unchecked
            {
                ulong h = (a ^ 0x9E3779B97F4A7C15UL) * 0xBF58476D1CE4E5B9UL;
                h = (h ^ (h >> 27) ^ b) * 0x94D049BB133111EBUL;
                return (uint)((h ^ (h >> 31)) >> 16);
            }
        }

        // Chaque gout compte moins que le precedent : avec quatre attirances et deux repulsions, un Sim reste aussi difficile qu'avec deux et une.
        private static readonly float[] sLikes = new float[] { 0f, 14f, 26f, 35f, 40f }, sDislikes = new float[] { 0f, 22f, 36f };
        private static float Step(float[] steps, int n) { return steps[Math.Max(0, Math.Min(n, steps.Length - 1))]; }

        // 0 a 100. chemistry : 0 a 1, propre a chaque couple et a chaque sens.
        public static float Attraction(float chemistry, bool gameSpark, int likes, int dislikes, float liking, bool romantic)
        {
            float a = 20f + 30f * chemistry + Step(sLikes, likes) - Step(sDislikes, dislikes) + 0.15f * liking;
            if (gameSpark) a += 15f;
            if (romantic) a += 10f;
            return Math.Max(0f, Math.Min(100f, a));
        }

        public static float DesireWeight(float attraction) { return attraction < 60f ? 0f : 0.8f + (attraction - 60f) / 22f; }

        public static float LibidoWeight(float libido) { return libido < 65f ? 0f : 1f + (libido - 65f) / 14f; }

        // Une nuit : 0 ratee, 1 agreable, 2 torride. roll entre 0 et 1.
        public static int NightQuality(float attraction, float liking, bool mood, float roll)
        {
            float q = 0.35f * attraction / 100f + 0.25f * Math.Max(0f, liking) / 100f + (mood ? 0.15f : 0f) + 0.35f * roll;
            return q >= 0.72f ? 2 : q >= 0.35f ? 1 : 0;
        }

        public static float JealousWeight(float doubt) { return doubt < 40f ? 0f : 1f + (doubt - 40f) / 11f; }

        // ----- Consequences des emotions negatives, a partir du niveau 2 -----

        // Celles qui gachent les bons moments. L'ennui se contente de freiner l'apprentissage.
        public static bool IsHeavy(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Angry:
                case Emotion.Sad:
                case Emotion.Scared:
                case Emotion.Tense:
                case Emotion.Embarrassed:
                case Emotion.Uncomfortable:
                case Emotion.Guilty:
                case Emotion.Lonely:
                case Emotion.Jealous: return true;
            }
            return false;
        }

        public static bool IsPleasant(Emotion e)
        {
            e = Emotions.Base(e);
            return e >= Emotion.Happy && e <= Emotion.Playful || e == Emotion.InLove || e == Emotion.Fulfilled
                || e == Emotion.Proud || e == Emotion.Curious || e == Emotion.Relieved;
        }

        // Heures perdues par un bon sentiment pour chaque heure vecue dans une emotion negative.
        public static float Wear(Emotion e, int level) { return level < 2 || !IsHeavy(e) ? 0f : level == 2 ? 0.5f : 1f; }

        // Points de besoin perdus en plus, par heure (un besoin va de -100 a 100).
        public static float NeedLoss(int level) { return level < 2 ? 0f : level == 2 ? 2f : 4f; }

        // ----- Ce qui reste apres coup -----

        // Le soulagement quand la cause d'une emotion penible disparait. peak : niveau le plus haut atteint. Un chagrin, lui, ne soulage pas.
        public static float ReliefWeight(Emotion e, int peak)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Scared:
                case Emotion.Tense:
                case Emotion.Guilty: return peak >= 3 ? 3.5f : peak == 2 ? 2.5f : 0f;
                case Emotion.Uncomfortable: return peak >= 3 ? 2.5f : 0f;
            }
            return 0f;
        }

        // Avec le temps, un bon souvenir se teinte de nostalgie. Un mauvais, ou une histoire d'amour, garde son emotion.
        public static Emotion Aged(Emotion e, bool painful, float days, bool elder)
        {
            if (painful || days < (elder ? 5f : 10f)) return e;
            return e == Emotion.Happy || e == Emotion.Confident || e == Emotion.Proud || e == Emotion.Playful || e == Emotion.Inspired ? Emotion.Nostalgic : e;
        }

        // ----- Duree selon l'age -----

        public static float AgeLinger(bool child, bool teen, bool elder) { return child ? 0.6f : teen ? 0.7f : elder ? 1.4f : 1f; }

        // ----- Travail -----

        // Points de performance gagnes ou perdus par niveau d'emotion.
        public static float WorkFactor(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Focused:
                case Emotion.Confident:
                case Emotion.Inspired: return 3f;
                case Emotion.Energized:
                case Emotion.Happy:
                case Emotion.Proud:
                case Emotion.Curious:
                case Emotion.Fulfilled: return 2f;
                case Emotion.Playful:
                case Emotion.Relieved:
                case Emotion.InLove: return 1f;
                case Emotion.Nostalgic:
                case Emotion.Lonely:
                case Emotion.Embarrassed: return -1f;
                case Emotion.Guilty:
                case Emotion.Sad:
                case Emotion.Tense:
                case Emotion.Scared:
                case Emotion.Uncomfortable:
                case Emotion.Jealous:
                case Emotion.Craving:
                case Emotion.Desire: return -2f;
                case Emotion.Angry:
                case Emotion.Bored:
                case Emotion.Dazed: return -3f;
            }
            return 0f;
        }

        // ----- Creations -----

        // Prime sur la valeur d'une oeuvre, par niveau. Le chagrin et la passion font vendre, l'ennui non.
        public static float ArtBonus(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Inspired: return 0.25f;
                case Emotion.Nostalgic:
                case Emotion.Lonely:
                case Emotion.Sad:
                case Emotion.Desire:
                case Emotion.InLove:
                case Emotion.Angry: return 0.15f;
                case Emotion.Bored:
                case Emotion.Dazed:
                case Emotion.Uncomfortable: return -0.05f;
            }
            return 0.08f;
        }

        // Ce qu'une oeuvre inspire a ceux qui la regardent.
        public static Emotion Aura(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Jealous: return Emotion.Tense;
                case Emotion.Guilty:
                case Emotion.Lonely:
                case Emotion.Craving: return Emotion.Sad;
                case Emotion.Proud: return Emotion.Confident;
                case Emotion.Relieved:
                case Emotion.Fulfilled: return Emotion.Happy;
            }
            return e;
        }

        // ----- Rumeurs -----

        // On croit moins facilement du mal d'un ami.
        public static float RumorDamage(float strength, float liking)
        {
            float d = strength * 1.5f;
            return liking >= 60f ? d * 0.4f : d;
        }

        // roll entre 0 et 1. Une histoire s'use en passant de bouche a oreille, sauf quand on aime en rajouter.
        public static float Retold(float strength, float roll, bool mean)
        {
            float s = strength * (0.65f + 0.3f * roll);
            return Math.Min(10f, mean ? s * 1.3f : s);
        }

        // ----- Ambiance du foyer : -2 glaciale, -1 lourde, 0 neutre, 1 chaleureuse, 2 rayonnante -----

        public static int HomeLevel(float mood)
        {
            if (mood <= -60f) return -2;
            if (mood <= -25f) return -1;
            if (mood >= 60f) return 2;
            return mood >= 25f ? 1 : 0;
        }

        public static float HomeWeight(float mood)
        {
            float m = Math.Abs(mood);
            return m < 25f ? 0f : Math.Min(1.8f, 0.6f + (m - 25f) / 60f);
        }

        // Numero de l'anniversaire du jour, ou 0.
        public static int AnniversaryOf(float eventHour, float now, int daysPerYear)
        {
            int days = (int)((now - eventHour) / 24f);
            return daysPerYear > 0 && days > 0 && days % daysPerYear == 0 ? days / daysPerYear : 0;
        }

        // Un moodlet revu trop souvent finit par lasser.
        public static float Habituation(float exposure) { return 1f / (1f + 0.25f * Math.Max(0f, exposure)); }

        // Souvenirs : les plus forts gardent toujours 30 % de leur force.
        public static float MemoryStrength(float initial, float days)
        {
            if (days < 0f) days = 0f;
            if (initial >= 8f) return initial * (0.3f + 0.7f * (float)Math.Exp(-days / 21f));
            return initial * (float)Math.Exp(-days / 7f);
        }
    }
}
