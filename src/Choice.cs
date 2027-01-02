using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Les fenetres a deux ou trois choix du jeu, avec des boutons a la taille du texte. Ceux du jeu ont une taille fixe :
    // un texte long recouvre le bouton voisin. Le texte passe ici a la ligne, et les boutons et la fenetre grandissent vers le bas.
    public static class Choice
    {
        private const float kSide = 0.07f, kAbove = 0.18f; // marge du texte, en part de la largeur et de la hauteur du bouton : suit l'echelle de l'interface

        // Toute question du mod passe par ici (tools/check_strings.py le verifie). A appeler depuis une tache.
        public static ThreeButtonDialog.ButtonPressed Three(string text, string first, string second, string third)
        {
            if (!ModalDialog.EnableModalDialogs) return default(ThreeButtonDialog.ButtonPressed); // comme le jeu
            using (ThreeButtonDialog d = new ThreeButtonDialog(text, first, second, third, new Vector2(-1f, -1f)))
            {
                Fit(d.ModalDialogWindow, first, second, third);
                d.StartModal();
                return d.Result;
            }
        }

        public static bool Two(string text, string yes, string no)
        {
            if (!ModalDialog.EnableModalDialogs) return false;
            using (TwoButtonDialog d = new TwoButtonDialog(text, yes, no, true, true, new Vector2(0f, 0f), false))
            {
                Fit(d.ModalDialogWindow, yes, no);
                d.StartModal();
                return d.Result;
            }
        }

        // Dans les deux fenetres, le message est l'enfant 1 et les boutons les enfants 2, 3 et 4. Au moindre souci, la fenetre du jeu reste telle quelle.
        private static void Fit(WindowBase window, params string[] captions)
        {
            List<Text> labels = new List<Text>();
            List<WindowBase> children = new List<WindowBase>();
            List<Rect> before = new List<Rect>();
            Rect frame = new Rect();
            try
            {
                if (window == null) return;
                Text prompt = window.GetChildByID(1, false) as Text;
                Button[] buttons = new Button[captions.Length];
                for (int i = 0; i < buttons.Length; i++) buttons[i] = window.GetChildByID((uint)(i + 2), false) as Button;
                if (prompt == null || Array.IndexOf(buttons, null) >= 0) return;

                frame = window.Area;
                for (uint i = 0; i < 64; i++)
                {
                    WindowBase child = window.GetChildByIndex(i);
                    if (child == null) break;
                    children.Add(child);
                    before.Add(child.Area);
                }
                Rect message = prompt.Area, row = buttons[0].Area;
                foreach (Button b in buttons) row = ChoiceRules.Around(row, b.Area); // l'arrondi des echelles decale un bouton d'un pixel
                Rect[] areas = new Rect[buttons.Length], sizes = new Rect[buttons.Length];

                float tallest = 0f;
                for (int i = 0; i < buttons.Length; i++)
                {
                    areas[i] = buttons[i].Area;
                    Text label = EmotionHud.CreateShown(window);
                    if (label == null) throw new InvalidOperationException("Choice: no label");
                    labels.Add(label);
                    TasteBoard.Style(label, false);
                    label.TextStyle = buttons[i].TextStyle;
                    label.TextColor = new Color(0xFF0B236D);
                    label.TooltipText = "";
                    sizes[i] = TasteBoard.Measure(label, captions[i], areas[i].Width * (1f - 2f * kSide));
                    if (!(sizes[i].Width > 1f && sizes[i].Height > 1f)) throw new InvalidOperationException("Choice: empty label"); // un bouton sans texte serait pire
                    tallest = Math.Max(tallest, sizes[i].Height);
                }
                prompt.AutoSize(true);
                float text = (float)Math.Ceiling(Math.Max(0f, prompt.Area.Height - message.Height));
                float taller = (float)Math.Ceiling(Math.Max(0f, tallest + 2f * kAbove * row.Height - row.Height));

                float half = (float)Math.Round((text + taller) / 2f);
                window.Area = EmotionHud.Box(frame.TopLeft.x, Math.Max(0f, frame.TopLeft.y - half), frame.Width, frame.Height + text + taller);
                // Apres la fenetre : certains enfants suivent deja ses bords, d'autres non.
                for (int i = 0; i < children.Count; i++)
                {
                    Rect a = before[i];
                    float top = ChoiceRules.Moved(a.TopLeft.y, ChoiceRules.Middle(message), ChoiceRules.Middle(row), text, taller);
                    float bottom = ChoiceRules.Moved(a.BottomRight.y, ChoiceRules.Middle(message), ChoiceRules.Middle(row), text, taller);
                    children[i].Area = EmotionHud.Box(a.TopLeft.x, top, a.Width, bottom - top);
                }
                for (int i = 0; i < buttons.Length; i++)
                {
                    Rect a = areas[i];
                    a = EmotionHud.Box(a.TopLeft.x, row.TopLeft.y + text, a.Width, row.Height + taller); // la meme hauteur pour tous
                    buttons[i].Area = a;
                    buttons[i].Caption = "";
                    labels[i].Area = EmotionHud.Box((float)Math.Round(a.TopLeft.x + (a.Width - sizes[i].Width) / 2f),
                        (float)Math.Round(a.TopLeft.y + (a.Height - sizes[i].Height) / 2f), sizes[i].Width + 1f, sizes[i].Height);
                    labels[i].MoveToFront();
                }
            }
            catch (Exception ex)
            {
                // Tout remettre comme le jeu l'avait fait : ses boutons repondent toujours.
                foreach (Text label in labels) label.Visible = false;
                if (children.Count > 0) window.Area = frame;
                for (int i = 0; i < before.Count; i++) children[i].Area = before[i];
                for (int i = 0; i < captions.Length && window != null; i++)
                {
                    WindowBase button = window.GetChildByID((uint)(i + 2), false);
                    if (button != null) button.Caption = captions[i];
                }
                Main.Error(ex);
            }
        }
    }

    public static class ChoiceRules
    {
        // Ou va un bord (y) quand le message grandit de text et les boutons de taller. Compare au milieu du message et des boutons,
        // pas a leurs bords : avec une interface agrandie, des bords alignes different d'une fraction de pixel.
        public static float Moved(float y, float messageMiddle, float buttonMiddle, float text, float taller)
        {
            return y + (y >= messageMiddle ? text : 0f) + (y >= buttonMiddle ? taller : 0f);
        }

        public static float Middle(Rect r) { return (r.TopLeft.y + r.BottomRight.y) / 2f; }

        // Le plus petit rectangle qui contient les deux.
        public static Rect Around(Rect a, Rect b)
        {
            return new Rect(new Vector2(Math.Min(a.TopLeft.x, b.TopLeft.x), Math.Min(a.TopLeft.y, b.TopLeft.y)),
                new Vector2(Math.Max(a.BottomRight.x, b.BottomRight.x), Math.Max(a.BottomRight.y, b.BottomRight.y)));
        }
    }
}
