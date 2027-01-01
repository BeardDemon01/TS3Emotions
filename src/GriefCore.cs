// Les etapes du deuil : durees et emotions. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum GriefStage { None = 0, Denial, Anger, Sorrow, Peace, Done }

    public static class GriefRules
    {
        public const int Distant = 0, Close = 1, Partner = 2; // lien avec le disparu, ecrit dans les sauvegardes
        private const float kShortest = 2f;

        // Heures d'un adulte sans trait particulier, pour un proche. Environ six jours et demi en tout.
        private static readonly float[] sHours = new float[] { 0f, 12f, 24f, 72f, 48f, 0f };
        private static readonly float[] sLength = new float[] { 0.5f, 1f, 1.25f };
        private static readonly float[] sForce = new float[] { 0.8f, 1f, 1.3f };

        private static int Bond(int bond) { return Math.Max(Distant, Math.Min(Partner, bond)); }

        // age : EmotionResolver.AgeLinger ; traits : produit des facteurs de chaque trait ; length : reglage du mod.
        public static float Hours(GriefStage stage, int bond, float age, float traits, float length)
        {
            if (stage <= GriefStage.None || stage >= GriefStage.Done) return 0f;
            return Math.Max(kShortest, sHours[(int)stage] * sLength[Bond(bond)] * age * Math.Max(0.3f, Math.Min(2.5f, traits)) * Math.Max(0.1f, length));
        }

        // progress : 0 au debut de l'etape, 1 a la fin. Le choc ou la colere restent entiers ; le chagrin et la nostalgie retombent peu a peu.
        public static void Feel(GriefStage stage, int bond, float progress, string label, List<Contribution> list)
        {
            float f = sForce[Bond(bond)], p = Math.Max(0f, Math.Min(1f, progress));
            switch (stage)
            {
                case GriefStage.Denial: list.Add(new Contribution(label, Emotion.Dazed, 4f * f, false)); break;
                case GriefStage.Anger:
                    list.Add(new Contribution(label, Emotion.Angry, 4f * f, false));
                    list.Add(new Contribution(label, Emotion.Sad, 2.6f * f, false));
                    break;
                case GriefStage.Sorrow: // entier pendant un tiers du temps, puis de moins en moins lourd
                    list.Add(new Contribution(label, Emotion.Sad, (5f - 2.5f * Math.Max(0f, (p - 1f / 3f) * 1.5f)) * f, false));
                    break;
                case GriefStage.Peace: list.Add(new Contribution(label, Emotion.Nostalgic, (2.5f - 1.2f * p) * f, false)); break;
            }
        }
    }
}
