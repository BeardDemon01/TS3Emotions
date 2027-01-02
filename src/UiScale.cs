using System;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Tiny UI Fix cherche ce type par son nom dans chaque mod charge, et remplace getUIScale par l'echelle choisie par le joueur.
    // Ne changer ni les noms ni la forme : son correctif pour EmotionsTS3 s'arrete aussi quand ce type existe.
    public static class TinyUIFixForTS3Integration
    {
        public delegate float FloatGetter();
        public static FloatGetter getUIScale = delegate { return 1f; };
    }

    // Nos fenetres sont ecrites en pixels d'une interface normale. Ici, le passage aux pixels de l'ecran.
    // Tiny UI Fix agrandit deja les fenetres et les polices du jeu : une mesure lue dans le jeu ne passe jamais par Px.
    // Sans lui, l'echelle vaut 1 et rien ne change.
    public static class UiScale
    {
        public static float Now
        {
            get
            {
                // Une panne de l'autre mod ne doit bloquer aucune fenetre.
                try { float s = TinyUIFixForTS3Integration.getUIScale(); return s > 0f && !float.IsInfinity(s) ? s : 1f; }
                catch (Exception) { return 1f; }
            }
        }

        public static float Px(float value)
        {
            float s = Now;
            return s == 1f ? value : (float)Math.Round(value * s);
        }

        // Un rectangle de nos fenetres. La taille est arrondie vers le haut : un texte rogne d'un pixel perdrait sa derniere ligne.
        public static Rect Box(float x, float y, float width, float height)
        {
            float s = Now;
            if (s == 1f) return EmotionHud.Box(x, y, width, height);
            return EmotionHud.Box((float)Math.Round(x * s), (float)Math.Round(y * s), (float)Math.Ceiling(width * s - 0.01f), (float)Math.Ceiling(height * s - 0.01f));
        }

        // Nos images ont la taille des fenetres qui les montrent : agrandies, il faut dire au jeu de les etirer.
        public static void Stretch(Text window)
        {
            float s = Now;
            if (s == 1f) return;
            StdDrawable std = window.Drawable as StdDrawable;
            if (std != null) std.ScaleType = StdDrawable.ScalingType.StretchImage;
            ImageDrawable image = window.Drawable as ImageDrawable;
            if (image != null) image.Scale = s;
        }

        // Largeur d'un texte sur une ligne. Agrandi, le jeu la mesure un peu trop courte, et le texte passerait a la ligne.
        public static void FitWidth(Text t)
        {
            t.AutoSize(false);
            if (Now == 1f) return;
            Rect a = t.Area;
            t.Area = EmotionHud.Box(a.TopLeft.x, a.TopLeft.y, (float)Math.Ceiling(a.Width) + 2f, a.Height);
        }
    }
}
