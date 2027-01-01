// Meteo et saisons : les regles seules. AUCUNE dependance au jeu, comme EmotionCore.cs.
using System;

namespace EmotionsTS3
{
    public enum Sky { Clear = 0, Fog, Rain, Snow }

    public static class ClimateRules
    {
        public const float SnowHours = 16f;     // duree de la joie des premiers flocons

        // Heures de pluie accumulees, trois fois limit au plus. Une eclaircie les efface deux fois plus vite : une averse ne compte pas.
        // limit : heures de pluie avant qu'elle pese (kLongRainHours).
        public static float Wet(float wet, float hours, Sky sky, float limit)
        {
            return Math.Max(0f, Math.Min(3f * Math.Max(1f, limit), wet + (sky == Sky.Rain ? hours : -2f * hours)));
        }

        // Sous 1, l'emotion ne se montre pas seule : c'est a deux fois limit. Jamais plus que le niveau 1, meme chez un hypersensible.
        public static float RainWeight(float wet, float limit)
        {
            limit = Math.Max(1f, limit);
            return wet < limit ? 0f : 0.7f + 0.3f * Math.Min(2f, wet / limit - 1f);
        }

        // age : heures depuis les premiers flocons. Pleine force pendant la premiere moitie, puis elle s'efface.
        public static float SnowWeight(float age)
        {
            if (age < 0f || age >= SnowHours) return 0f;
            return 1.6f * Math.Min(1f, 2f * (1f - age / SnowHours));
        }

        // La prochaine neige sera-t-elle de nouveau la premiere ? quiet : heures sans neige. mild : printemps ou ete.
        // Les vingt jours servent aux parties sans printemps ni ete.
        public static bool NewYear(float quiet, bool mild) { return quiet >= (mild ? 72f : 480f); }

        public const float NightWeight = 1.2f;  // dehors, une belle nuit d'ete

        public static Emotion RainEmotion(bool child) { return child ? Emotion.Bored : Emotion.Sad; }

        public static Emotion SnowEmotion(bool child, bool teen, bool elder) { return child || teen ? Emotion.Playful : elder ? Emotion.Nostalgic : Emotion.Happy; }
    }
}
