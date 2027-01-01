using System;

namespace EmotionsTS3
{
    // Ce que le caractere d'un animal change a ses reactions.
    [Flags]
    public enum PetNature { None = 0, Warm = 1, Distant = 2, Timid = 4, Bold = 8 }

    public enum PetFright { None, Hide, Stand }

    // Regles des animaux face aux emotions, sans le jeu (tests/ActionTests.cs). Les gestes sont dans Pets.cs.
    public static class PetRules
    {
        public const float ComfortCooldown = 4f, FrightCooldown = 3f; // heures de jeu
        public const float MinLiking = 20f;

        public static bool Soothes(Emotion e)
        {
            e = Emotions.Base(e);
            return e == Emotion.Sad || e == Emotion.Lonely || e == Emotion.Scared;
        }

        // Chance en %, a chaque tour de dix minutes, que l'animal vienne consoler.
        public static float ComfortChance(Emotion e, int level, float liking, PetNature nature)
        {
            if (level < 2 || liking < MinLiking || !Soothes(e)) return 0f;
            float chance = 6f * level + (Math.Min(100f, liking) - MinLiking) * 0.1f;
            if ((nature & PetNature.Warm) != 0) chance *= 1.6f;
            if ((nature & PetNature.Distant) != 0) chance *= 0.4f;
            return chance;
        }

        // Chance en % de reagir a des cris. noise : voir Pets.
        public static float FrightChance(float noise, PetNature nature)
        {
            if ((nature & PetNature.Timid) != 0) noise *= 1.6f;
            if ((nature & PetNature.Bold) != 0) noise *= 0.5f;
            return Math.Min(95f, noise);
        }

        // Le plus hardi fait face ; un animal a la fois craintif et hardi se cache.
        public static PetFright Fright(float noise, PetNature nature, float roll)
        {
            if (roll >= FrightChance(noise, nature)) return PetFright.None;
            return (nature & PetNature.Bold) != 0 && (nature & PetNature.Timid) == 0 ? PetFright.Stand : PetFright.Hide;
        }
    }
}
