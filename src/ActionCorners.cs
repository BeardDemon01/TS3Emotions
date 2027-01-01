using System;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Une interaction qui vient d'une emotion : son bouton porte un coin de cette couleur.
    public interface IFeltAction { Emotion Feeling { get; } }

    // Coin colore sur les actions d'emotion du menu circulaire, comme dans Les Sims 4.
    // Le coin est une petite fenetre ajoutee dans chaque bouton du jeu : rien du menu n'est remplace.
    public static class ActionCorners
    {
        private const float kSize = 16f;          // taille de l'image (tools/make_corners.py)
        private const float kHalfHeight = 12f;    // moitie de la hauteur d'un bouton, son texte etant au milieu
        private const float kMargin = 6f;         // bord transparent d'un bouton, s'il ne se laisse pas mesurer
        private const int kReach = 30;            // largeur maximale de ce bord
        private const uint kId = 0xE3070000;      // le jeu retrouve ses propres morceaux de bouton par les numeros 1 a 4

        private const uint kShownEvent = 33;      // WindowBase.VisibilityChange, que les DLL de compilation cachent

        private static PieMenu sMenu;             // menu suivi en ce moment
        private static PieMenu sBuilt;            // menu qui porte deja nos coins : ils resservent a la partie suivante
        private static readonly Text[] sCorners = new Text[13];
        private static readonly float[] sMargins = new float[13];
        private static bool sWaiting, sFailed;

        // Appele regulierement par EmotionHud : le menu du jeu peut etre recree.
        public static void Install()
        {
            PieMenu menu = PieMenu.Instance;
            if (sFailed || !Main.kActionCorners || (object)menu == (object)sMenu) return;
            sMenu = null;
            sWaiting = false;
            if (menu == null) return;
            if ((object)menu != (object)sBuilt)
            {
                Array.Clear(sCorners, 0, sCorners.Length);
                for (int i = 0; i < sMargins.Length; i++) sMargins[i] = -1f;
                sBuilt = menu;
            }
            sMenu = menu;
            foreach (Window button in menu.mItemButtons)
                if (button != null) UIManager.RegisterEvent(button, kShownEvent, new UIEventHandler<UIVisibilityChangeEventArgs>(OnButtonShown));
        }

        public static void Close()
        {
            if (sMenu != null && (object)sMenu == (object)PieMenu.Instance)
            {
                foreach (Window button in sMenu.mItemButtons)
                    if (button != null) UIManager.DeRegisterEvent(button, kShownEvent, new UIEventHandler<UIVisibilityChangeEventArgs>(OnButtonShown));
                foreach (Text corner in sCorners) if (corner != null) corner.Visible = false;
            }
            sMenu = null;
            sWaiting = false;
            sFailed = false;
        }

        // Le jeu montre ses boutons un par un, avant le menu lui-meme : tout colorer ensuite, en une fois.
        private static void OnButtonShown(WindowBase sender, UIVisibilityChangeEventArgs args)
        {
            try
            {
                if (!args.Visible || sWaiting || sFailed) return;
                sWaiting = true;
                Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(Refresh));
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Refresh()
        {
            sWaiting = false;
            if (sFailed || sMenu == null || (object)sMenu != (object)PieMenu.Instance) return;
            try
            {
                for (int i = 0; i < sCorners.Length; i++)
                {
                    Window button = sMenu.mItemButtons[i];
                    Emotion e = button == null || !button.Visible ? Emotion.Fine : FeelingOf(button.Tag as MenuItem);
                    if (e != Emotion.Fine) Show(i, button, EmotionStyle.VividColor(e));
                    else if (sCorners[i] != null && sCorners[i].Visible) sCorners[i].Visible = false;
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Une panne des coins ne doit rien couter d'autre que les coins.
        private static void Fail(Exception ex)
        {
            try { Close(); } catch (Exception) { }
            sFailed = true;
            Main.Error(ex);
        }

        // L'emotion d'une action ; pour un sous-menu, celle de toutes ses actions, si c'est la meme.
        public static Emotion FeelingOf(MenuItem item)
        {
            if (item == null) return Emotion.Fine;
            if (item.mTag != null) return FeelingOf(item.mTag as InteractionObjectPair);
            Emotion all = Emotion.Fine;
            foreach (MenuItem child in item.mChildren)
            {
                Emotion e = FeelingOf(child.mTag as InteractionObjectPair);
                if (e == Emotion.Fine || all != Emotion.Fine && e != all) return Emotion.Fine;
                all = e;
            }
            return all;
        }

        private static Emotion FeelingOf(InteractionObjectPair iop)
        {
            IFeltAction action = iop == null ? null : iop.InteractionDefinition as IFeltAction;
            return action == null ? Emotion.Fine : action.Feeling;
        }

        // Les boutons 1 a 5 sont a gauche du menu : leur coin libre est en haut a gauche. Les autres, en haut a droite.
        public static bool OnLeft(int index) { return index >= 1 && index <= 5; }

        private static void Show(int i, Window button, Color color)
        {
            Text label = sMenu.mItemText[i];
            if (label == null) return;
            bool left = OnLeft(i);
            if (sCorners[i] == null)
            {
                Text made = EmotionHud.Create(button);
                if (made == null) return;
                made.ID = kId + (uint)i;
                made.Caption = "";
                made.TooltipText = "";
                made.Visible = false;
                if (!EmotionHud.SetBackground(made, left ? "emotionsts3_corner_left" : "emotionsts3_corner_right")) return;
                sCorners[i] = made;
            }
            Text corner = sCorners[i];
            Rect text = label.Area;
            float width = button.Area.Width, middle = (float)Math.Round((text.TopLeft.y + text.BottomRight.y) / 2f);
            if (sMargins[i] < 0f)
            {
                corner.Visible = false;
                sMargins[i] = Measure(button, left, width, middle);
            }
            float x = left ? sMargins[i] : width - sMargins[i] - kSize;
            corner.Area = EmotionHud.Box(x + Main.kCornerOffsetX * (left ? -1f : 1f), middle - kHalfHeight + Main.kCornerOffsetY, kSize, kSize);
            corner.ShadeColor = color;
            corner.Visible = true;
            corner.MoveToFront();
            corner.Invalidate();
        }

        // L'image d'un bouton a un bord transparent, pour son ombre. Le jeu sait ou le bouton se clique : chercher ce point
        // depuis l'exterieur. Un resultat de 0 veut dire que tout le cadre se clique, il n'apprend rien.
        private static float Measure(Window button, bool left, float width, float y)
        {
            for (int d = 0; d <= kReach; d++)
            {
                WindowBase hit = UIManager.GetWindowFromPoint(button.WindowToScreen(new Vector2(left ? d + 0.5f : width - d - 0.5f, y)));
                for (int up = 0; up < 3 && hit != null; up++, hit = hit.Parent)
                    if (hit == button) return d == 0 ? kMargin : d;
            }
            return kMargin;
        }
    }
}
