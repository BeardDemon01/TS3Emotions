using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Couleurs et icones. Les memes couleurs sont dans tools/make_icons.py.
    public static class EmotionStyle
    {
        private static readonly uint[] sColors = new uint[]
        {
            0xFFFFFFFF, 0xFF8BD450, 0xFF6FA8F5, 0xFFF5923E, 0xFFF578B4, 0xFF9A86EA, 0xFF4FCFC4, 0xFFF9CF45,
            0xFFEB5545, 0xFFA3AAB3, 0xFFBE9BD8, 0xFFF2AE8C, 0xFF5B86CF, 0xFF7C6BA6, 0xFFD98A4A, 0xFFB3B45C,
            0xFFE0366B, 0xFFFF8FA3, 0xFF6FAE4E, 0xFFB5568F, 0xFFFFB37A,
            0xFFB8860B, 0xFFB08968, 0xFF2FA8D8, 0xFFA8E0C0, 0xFF7A5C61, 0xFF4A6A7C
        };

        private static uint Raw(Emotion e)
        {
            CustomEmotion c = Emotions.Find(e);
            return c != null && c.HasColor ? c.Color : sColors[(int)Emotions.Base(e)];
        }

        public static Color ColorOf(Emotion e) { return new Color(Raw(e)); }

        // Version claire, pour que le texte sombre reste lisible.
        public static Color Pastel(Emotion e)
        {
            uint c = Raw(e);
            uint r = (((c >> 16) & 0xFF) + 0xFF) / 2, g = (((c >> 8) & 0xFF) + 0xFF) / 2, b = ((c & 0xFF) + 0xFF) / 2;
            return new Color(0xFF000000 | (r << 16) | (g << 8) | b);
        }

        // Version plus vive, pour le plumbob : il emet de la lumiere, et les couleurs douces y paraissent blanches.
        public static Vector3 Vivid(Emotion e)
        {
            uint c = Raw(e);
            float r = ((c >> 16) & 0xFF) / 255f, g = ((c >> 8) & 0xFF) / 255f, b = (c & 0xFF) / 255f;
            float max = System.Math.Max(r, System.Math.Max(g, b)), low = System.Math.Min(r, System.Math.Min(g, b)) * 0.6f;
            float k = max > low ? max / (max - low) : 0f;
            return new Vector3((r - low) * k, (g - low) * k, (b - low) * k);
        }

        // La couleur du plumbob, pour les coins du menu : les boutons du jeu sont bleu clair, une couleur douce s'y perd.
        public static Color VividColor(Emotion e)
        {
            Vector3 v = Vivid(e);
            return new Color(0xFF000000 | ((uint)(v.x * 255f) << 16) | ((uint)(v.y * 255f) << 8) | (uint)(v.z * 255f));
        }

        // Version foncee, lisible sur le bleu clair des infobulles.
        public static Color Dark(Emotion e)
        {
            if (e == Emotion.Fine) return new Color(0xFF1C2C6E);
            uint c = Raw(e);
            return new Color(0xFF000000 | (((c >> 16) & 0xFF) * 6 / 10 << 16) | (((c >> 8) & 0xFF) * 6 / 10 << 8) | ((c & 0xFF) * 6 / 10));
        }

        public static string Icon(Emotion e, int level)
        {
            if (level < 1) level = 1;
            CustomEmotion c = Emotions.Find(e);
            return (c != null && c.Icon != null ? c.Icon : "emotionsts3_" + (int)Emotions.Base(e)) + "_" + level;
        }

        // Image de la plaque du panneau.
        public static string Plate(Emotion e, int level)
        {
            CustomEmotion c = Emotions.Find(e);
            return (c != null && c.Icon != null ? c.Icon + "_plate" : "emotionsts3_plate_" + (int)Emotions.Base(e)) + "_" + level;
        }

        public static ResourceKey IconKey(Emotion e, int level) { return ResourceKey.CreatePNGKey(Icon(e, level), 0); }
    }
}
