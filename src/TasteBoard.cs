using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // La page des attirances : sept cases en haut (quatre attirances, deux repulsions, l'orientation), et dessous la grille d'icones de la case choisie.
    // La meme sert dans l'onglet du CAS et dans la fenetre en jeu. Tailles des images : tools/make_taste_icons.py.
    public class TasteBoard
    {
        public const float Width = 268f, Height = 280f;
        private const float kCell = 44f, kIcon = 32f, kBadge = 16f, kStepX = 52f, kStepY = 48f, kCaptionX = 4f + 2 * kStepX; // le nom du choix, a droite des repulsions
        private const int kCells = 10, kOrientation = TasteRules.Slots;

        private class Cell { public Text Slot, Icon, Badge; public int Value; }
        private delegate void Clicked();

        private readonly WindowBase mParent;
        private readonly float mX, mY;
        private readonly string mTitle;
        private readonly List<Text> mAll = new List<Text>();
        private readonly Cell[] mTop = new Cell[kOrientation + 1], mCells = new Cell[kCells];
        private readonly Text[] mGroups = new Text[TasteRules.Groups.Length], mGroupIcons = new Text[TasteRules.Groups.Length];
        private Text mCaption, mHeadOne, mLineOne, mHeadTwo, mLineTwo;
        private SimDescription mSim;
        private int mSlot, mGroup;
        private string mShown = "";

        // Tout est cree cache : Show l'affiche.
        public TasteBoard(WindowBase parent, float x, float y, string title)
        {
            mParent = parent; mX = x; mY = y; mTitle = title;
            Label(null, mTitle, 9f, true);
            Picture("emotionsts3_line", 0f, 20f, Width, 3f);
            Text dice = Picture("emotionsts3_dice", Width - 22f, -4f, 22f, 22f);
            Listen(dice, Shuffle);
            dice.TooltipText = EmotionText.Get("PickRandom");
            for (int i = 0; i <= kOrientation; i++)
            {
                int slot = i;
                mTop[i] = NewCell(delegate { mSlot = slot; if (slot < kOrientation) ShowGroupOf(slot); });
                // Quatre attirances ; dessous, les deux repulsions ; l'orientation un peu a part, a droite.
                if (i == kOrientation) Move(mTop[i], 4f + 4 * kStepX, 28f);
                else if (i < TasteRules.Likes) Move(mTop[i], 4f + i * kStepX, 28f);
                else Move(mTop[i], 4f + (i - TasteRules.Likes) * kStepX, 28f + kStepY);
                if (i < kOrientation) EmotionHud.SetBackground(mTop[i].Badge, i >= TasteRules.Likes ? "emotionsts3_badge_off" : "emotionsts3_badge_like");
            }
            mCaption = Label(null, "", 98f, false, kCaptionX);
            for (int i = 0; i < mGroups.Length; i++)
            {
                int group = i;
                mGroups[i] = Picture("emotionsts3_group", 4f + i * kStepX, 126f, kCell, 28f);
                mGroupIcons[i] = Picture("emotionsts3_group_" + i, 4f + i * kStepX + 11f, 129f, 22f, 22f);
                mGroups[i].TooltipText = EmotionText.Get("Group" + i);
                Listen(mGroups[i], delegate { mGroup = group; });
            }
            mHeadOne = Label(null, "", 165f, true);
            mLineOne = Picture("emotionsts3_line", 0f, 176f, Width, 3f);
            mHeadTwo = Label(null, EmotionText.Get("PickLove"), 218f, true);
            mLineTwo = Picture("emotionsts3_line", 0f, 229f, Width, 3f);
            for (int i = 0; i < kCells; i++)
            {
                int cell = i;
                mCells[i] = NewCell(delegate { Pick(cell); });
            }
            Hide();
        }

        // ----- Fenetres -----

        private Text New()
        {
            Text t = EmotionHud.Create(mParent);
            if (t == null) throw new InvalidOperationException("Attraction board: no window");
            mAll.Add(t);
            t.Caption = "";
            return t;
        }

        private Text Picture(string png, float x, float y, float width, float height)
        {
            Text t = New();
            EmotionHud.SetBackground(t, png);
            t.Area = Place(x, y, width, height);
            return t;
        }

        private Rect Place(float x, float y, float width, float height)
        {
            return EmotionHud.Box((float)Math.Round(mX + x), (float)Math.Round(mY + y), width, height);
        }

        // Texte centre en hauteur sur middle : la marge interne du modele n'y change rien.
        private Text Label(Text t, string caption, float middle, bool heading) { return Label(t, caption, middle, heading, 0f); }

        private Text Label(Text t, string caption, float middle, bool heading, float x)
        {
            if (t == null)
            {
                t = New();
                EmotionHud.SetBackground(t, "emotionsts3_empty");
                t.TextBorder = new Rect(0f, 0f, 0f, 0f);
                t.TextColor = new Color(heading ? 0xFF444FAAu : 0xFF1C2C55u); // couleurs des titres et des textes du panneau
            }
            t.WordWrap = Text.TextWrapModes.kTWOn;
            t.Caption = caption;
            t.Area = EmotionHud.Box(0f, 0f, Width - x, 10f);
            t.AutoSize(false);
            if (t.Area.Width > Width - x) t.Area = EmotionHud.Box(0f, 0f, Width - x, 10f);
            t.AutoSize(true);
            Rect box = t.Area;
            t.Area = Place(x, middle - box.Height / 2f, box.Width + 1f, box.Height);
            return t;
        }

        private Cell NewCell(Clicked action)
        {
            Cell c = new Cell();
            c.Slot = Picture("emotionsts3_slot", 0f, 0f, kCell, kCell);
            c.Icon = Picture("emotionsts3_empty", 0f, 0f, kIcon, kIcon);
            c.Badge = Picture("emotionsts3_empty", 0f, 0f, kBadge, kBadge);
            Listen(c.Slot, action); // l'icone et le coeur, poses dessus, laissent passer la souris
            return c;
        }

        private void Move(Cell c, float x, float y)
        {
            c.Slot.Area = Place(x, y, kCell, kCell);
            c.Icon.Area = Place(x + (kCell - kIcon) / 2f, y + (kCell - kIcon) / 2f, kIcon, kIcon);
            c.Badge.Area = Place(x + kCell - kBadge + 3f, y + kCell - kBadge + 3f, kBadge, kBadge);
        }

        private void Listen(Text t, Clicked action)
        {
            t.IgnoreMouse = false;
            t.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args)
            {
                try
                {
                    if (args.MouseKey != MouseKeys.kMouseLeft || mSim == null) return;
                    args.Handled = true;
                    action();
                    mShown = "";
                    Show(mSim);
                }
                catch (Exception ex) { Main.Error(ex); }
            };
        }

        private static void See(Text t, bool visible) { if (t.Visible != visible) t.Visible = visible; }
        private static void See(Cell c, bool visible) { See(c.Slot, visible); See(c.Icon, visible); See(c.Badge, visible); }

        public void Hide()
        {
            mSim = null;
            mShown = "";
            foreach (Text t in mAll) See(t, false);
        }

        // ----- Contenu -----

        public static string TasteIcon(int taste) { return "emotionsts3_taste_" + (taste < 0 ? "none" : taste.ToString()); }

        public void Show(SimDescription d)
        {
            SimState s = Tastes.StateOf(d);
            int[] now = Tastes.Of(d);
            int attracted = (int)Orientation.Of(s), love = (int)Orientation.StyleOf(s);
            string key = d.SimDescriptionId + "|" + now[0] + "|" + now[1] + "|" + now[2] + "|" + now[3] + "|" + now[4] + "|" + now[5] + "|" + attracted + "|" + love + "|" + mSlot + "|" + mGroup;
            if (key == mShown) return;
            if (mSim == null) foreach (Text t in mAll) See(t, true);
            mSim = d;
            mShown = key;

            for (int i = 0; i < kOrientation; i++) Fill(mTop[i], TasteIcon(now[i]), mSlot == i, SlotText(i, Tastes.Name(now[i])));
            string orientation = EmotionText.Get("OrientationNow", Orientation.Describe(s));
            Fill(mTop[kOrientation], "emotionsts3_orient_" + attracted, mSlot == kOrientation, orientation);
            See(mTop[kOrientation].Badge, false);
            Label(mCaption, mSlot == kOrientation ? orientation : SlotText(mSlot, Tastes.Name(now[mSlot])), 98f, false, kCaptionX);

            bool tastes = mSlot != kOrientation, styles = !tastes && attracted != (int)Attracted.Nobody;
            for (int i = 0; i < mGroups.Length; i++)
            {
                See(mGroups[i], tastes);
                See(mGroupIcons[i], tastes);
                if (tastes) EmotionHud.SetBackground(mGroups[i], i == mGroup ? "emotionsts3_group_on" : "emotionsts3_group");
            }
            See(mHeadTwo, styles);
            See(mLineTwo, styles);
            Label(mHeadOne, EmotionText.Get(tastes ? "Group" + mGroup : "PickAttracted"), tastes ? 165f : 140f, true);
            mLineOne.Area = Place(0f, tastes ? 176f : 151f, Width, 3f);

            int used = 0;
            if (tastes)
            {
                Put(used++, -1, 0, 183f, TasteIcon(-1), now[mSlot] < 0, EmotionText.Get("TasteNone"), null);
                foreach (int taste in TasteRules.Groups[mGroup])
                {
                    int at = Array.IndexOf(now, taste);
                    string badge = at < 0 ? null : at < TasteRules.Likes ? "emotionsts3_badge_like" : "emotionsts3_badge_off";
                    Put(used, taste, used, 183f, TasteIcon(taste), taste == now[mSlot], Tastes.Name(taste), badge);
                    used++;
                }
            }
            else
            {
                for (int i = 0; i < 5; i++) Put(used++, i, i, 158f, "emotionsts3_orient_" + i, i == attracted, EmotionText.Get("Attracted" + i) + "\n" + EmotionText.Get("AttractedTip" + i), null);
                for (int i = 0; styles && i < 3; i++) Put(used++, 10 + i, i, 236f, "emotionsts3_love_" + i, i == love, EmotionText.Get("Love" + i) + "\n" + EmotionText.Get("LoveTip" + i), null);
            }
            for (; used < kCells; used++) See(mCells[used], false);
        }

        private static string SlotText(int slot, string name) { return EmotionText.Get(slot >= TasteRules.Likes ? "CasOff" : "CasLike", name); }

        private static void Fill(Cell c, string png, bool on, string tip)
        {
            EmotionHud.SetBackground(c.Slot, on ? "emotionsts3_slot_on" : "emotionsts3_slot");
            EmotionHud.SetBackground(c.Icon, png);
            c.Slot.TooltipText = tip;
        }

        private void Put(int cell, int value, int place, float top, string png, bool on, string tip, string badge)
        {
            Cell c = mCells[cell];
            c.Value = value;
            Move(c, 4f + place % 5 * kStepX, top + place / 5 * kStepY);
            Fill(c, png, on, tip);
            See(c, true);
            See(c.Badge, badge != null);
            if (badge != null) EmotionHud.SetBackground(c.Badge, badge);
        }

        // ----- Choix -----

        // Ouvre la categorie de ce qui est deja choisi.
        private void ShowGroupOf(int slot)
        {
            int group = TasteRules.GroupOf(Tastes.Of(mSim)[slot]);
            if (group >= 0) mGroup = group;
        }

        private void Pick(int cell)
        {
            Choose(mSim, mSlot, mCells[cell].Value);
            Changed(mSim);
        }

        private void Shuffle()
        {
            Tastes.Forget(mSim);
            Changed(mSim);
        }

        // slot 0 a 5 : un gout ; ensuite, orientation (0 a 4), puis facon d'aimer (10 a 12).
        public static void Choose(SimDescription d, int slot, int value)
        {
            if (slot == kOrientation)
            {
                Tastes.StateOf(d);
                SimState s = Store.Get(d.SimDescriptionId);
                if (value >= 10) s.LoveStyle = value - 10; else Orientation.Choose(d, s, (Attracted)value);
                return;
            }
            Tastes.Choose(d, slot, value);
        }

        private static void Changed(SimDescription d)
        {
            Intimacy.Reset();
            if (d.CreatedSim == null || Store.sDisabled || TastePanel.InCas) return; // apres le CAS, le prochain calcul s'en charge
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { if (d.CreatedSim != null) EmotionEngine.Update(d.CreatedSim); }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }
    }

    // La meme page dans une fenetre, en jeu (plaque de l'emotion) ou depuis le menu "..." du CAS.
    public static class TastePanel
    {
        private const float kWidth = 316f, kHeight = 350f;

        private static Layout sLayout;
        private static Text sRoot;
        private static TasteBoard sBoard;
        private static SimDescription sSim;
        private static bool sCas;

        public static bool InCas { get { return CASPuck.Instance != null; } }

        // Faux si la fenetre n'a pas pu s'ouvrir.
        public static bool Open(SimDescription d)
        {
            Close();
            try
            {
                sCas = InCas;
                sLayout = UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey(SimpleTextTooltip.kLayoutName, 0), sCas ? UICategory.CAS : UICategory.NewHUD);
                sRoot = sLayout == null ? null : sLayout.GetWindowByExportID(SimpleTextTooltip.kTooltipWinExportID) as Text;
                if (sRoot == null || !EmotionHud.SetBackground(sRoot, "emotionsts3_panel")) { Close(); return false; }
                sRoot.Caption = "";
                sRoot.ShadeColor = new Color(0xFFFFFFFF);
                sRoot.IgnoreMouse = false; // un clic a cote d'une icone ne doit pas atteindre la ville
                sRoot.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; };
                sRoot.MouseDown += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; };
                Rect screen = UIManager.GetMainWindow().Area;
                sRoot.Area = EmotionHud.Box((float)Math.Round((screen.Width - kWidth) / 2f), (float)Math.Round((screen.Height - kHeight) / 2f), kWidth, kHeight);
                sBoard = new TasteBoard(sRoot, 18f, 26f, EmotionText.Get("PickTitle", d.FirstName));
                sBoard.Show(d);

                Text close = EmotionHud.Create(sRoot);
                EmotionHud.SetBackground(close, "emotionsts3_close");
                close.Caption = "";
                close.Area = EmotionHud.Box(kWidth - 30f, 6f, 24f, 24f);
                close.IgnoreMouse = false;
                close.TooltipText = EmotionText.Get("PickClose");
                close.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; Close(); };
                if (d.CreatedSim != null)
                {
                    Text look = EmotionHud.Create(sRoot);
                    EmotionHud.SetBackground(look, "emotionsts3_empty");
                    look.TextColor = new Color(0xFF1C2C55);
                    look.Caption = EmotionText.Get("CasLook", Tastes.LookText(d.CreatedSim));
                    look.Area = EmotionHud.Box(12f, 312f, kWidth - 24f, 30f);
                }
                sSim = d;
                sRoot.MoveToFront();
                return true;
            }
            catch (Exception ex) { Main.Error(ex); Close(); return false; }
        }

        // Appele a chaque image : se ferme si le joueur change de Sim, de mode ou d'ecran.
        public static void Refresh()
        {
            if (sSim == null) return;
            bool cas = InCas;
            Sims3.Gameplay.Actors.Sim active = cas ? null : Sims3.Gameplay.Actors.Sim.ActiveActor;
            if (cas != sCas || Store.sDisabled || !cas && (!GameStates.IsLiveState || active == null || active.SimDescription != sSim) || cas && CasTastes.Current() != sSim) Close();
        }

        public static void Close()
        {
            Layout layout = sLayout;
            Text root = sRoot;
            sLayout = null; sRoot = null; sBoard = null; sSim = null;
            if (layout == null) return;
            try
            {
                if (root != null) root.Visible = false;
                // Jamais pendant un clic dans cette meme fenetre.
                Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
                {
                    try { layout.Shutdown(); layout.Dispose(); }
                    catch (Exception ex) { Main.Error(ex); }
                }));
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Nouveau monde : l'ancienne fenetre n'existe plus.
        public static void Reset() { sLayout = null; sRoot = null; sBoard = null; sSim = null; }
    }

    // Dans le CAS : un quatrieme onglet du panneau Personnalite, et la meme page par le menu "...".
    // Aucun fichier de l'interface n'est remplace, donc pas de conflit avec les mods qui changent cet ecran.
    // La page prend la place du contenu de l'onglet du coeur, cache puis remis tel quel : le fond et la taille restent ceux du jeu.
    // Une erreur ici remet tout en place et retire l'onglet pour la session : le CAS doit toujours continuer.
    public static class CasTastes
    {
        private static CASCharacter sPanel;
        private static Text sTab;
        private static Button[] sTabs;
        private static TasteBoard sBoard;
        private static readonly List<WindowBase> sHidden = new List<WindowBase>();
        private static bool sOpen, sFailed;
        private static string sTabShown = "";

        // Le Sim en cours de creation ou de modification, s'il a l'age.
        public static SimDescription Current()
        {
            CASLogic cas = CASLogic.Instance;
            if (cas == null || !cas.mActive || !Main.kAttraction || Store.sDisabled || cas.IsEditingMannequin) return null;
            // Miroir et commode travaillent sur une copie : c'est l'original qu'il faut changer.
            SimDescription d = cas.mSimDescEditExisting != null ? cas.mSimDescEditExisting : cas.CurrentSimDescription as SimDescription;
            if (d == null || d.SimDescriptionId == 0 || !d.IsHuman || d.IsEP11Bot) return null;
            CASAgeGenderFlags age = cas.Age;
            return age == CASAgeGenderFlags.YoungAdult || age == CASAgeGenderFlags.Adult || age == CASAgeGenderFlags.Elder ? d : null;
        }

        // Appele a chaque image par GameMenus.
        public static void Refresh()
        {
            CASCharacter panel = CASCharacter.gSingleton;
            if (panel == null || sFailed) { Forget(); return; }
            try
            {
                if ((object)panel != (object)sPanel) Create(panel);
                if (sTab == null) return;
                SimDescription d = Current();
                if (sTab.Visible != (d != null)) sTab.Visible = d != null;
                if (!sOpen) return;
                if (d == null) Leave(true);
                else if (!panel.mVoicesWindow.Visible) Leave(false); // le jeu a change d'onglet de lui-meme
                else sBoard.Show(d);
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Le jeu detruit nos fenetres avec les siennes.
        private static void Forget()
        {
            sPanel = null; sTab = null; sTabs = null; sBoard = null;
            sOpen = false;
            sTabShown = "";
            sHidden.Clear();
        }

        public static void Reset() { Forget(); sFailed = false; }

        private static void Fail(Exception ex)
        {
            sFailed = true;
            try { PutBack(); } catch (Exception) { }
            try { if (sBoard != null) sBoard.Hide(); } catch (Exception) { }
            try { if (sTab != null) sTab.Visible = false; } catch (Exception) { }
            Forget();
            Main.Error(ex); // le menu "..." reste disponible
        }

        // Place d'une fenetre dans le panneau, quel que soit son parent direct.
        private static Rect Place(WindowBase w, WindowBase panel)
        {
            float x = 0f, y = 0f;
            Rect own = w.Area;
            WindowBase p = w.Parent;
            for (int i = 0; i < 20 && p != null && p != panel; i++) { x += p.Area.TopLeft.x; y += p.Area.TopLeft.y; p = p.Parent; }
            return EmotionHud.Box(own.TopLeft.x + x, own.TopLeft.y + y, own.Width, own.Height);
        }

        private static void Create(CASCharacter panel)
        {
            Forget();
            Button[] tabs = new Button[3];
            for (uint i = 0; i < 3; i++) tabs[i] = panel.GetChildByID((uint)CASCharacter.ControlIDs.TraitsTab + i, false) as Button;
            if (tabs[0] == null || tabs[1] == null || tabs[2] == null || panel.mVoicesWindow == null || panel.mPitchSlider == null || panel.mButtonFavoriteColor == null) return; // panneau pas encore pret
            sPanel = panel;
            if (!Main.kCasButton) return;
            sTabs = tabs;
            sTab = EmotionHud.Create(panel);
            if (sTab == null) return;
            sTab.Visible = false;
            sTab.Caption = "";
            // Sous le troisieme onglet, avec le meme ecart qu'entre les deux derniers.
            Rect last = tabs[2].Area;
            float x = last.TopLeft.x + Main.kCasButtonOffsetX, y = last.TopLeft.y + (last.TopLeft.y - tabs[1].Area.TopLeft.y) + Main.kCasButtonOffsetY;
            sTab.Area = EmotionHud.Box((float)Math.Round(x + (last.Width - 36f) / 2f), (float)Math.Round(y + (last.Height - 38f) / 2f), 36f, 38f);
            sTab.TooltipText = EmotionText.Get("PlateTastes");
            sTab.IgnoreMouse = false;
            sTab.MouseUp += new UIEventHandler<UIMouseEventArgs>(OnTab);
            foreach (Button tab in tabs)
            {
                Button theirs = tab;
                // Le clic seul ne suffit pas : un onglet que le jeu croit deja choisi pourrait ne pas l'envoyer.
                tab.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { OnTheirTab(theirs); };
                tab.Click += delegate(WindowBase sender, UIButtonClickEventArgs args) { OnTheirTab(theirs); };
            }
            Paint(false);
        }

        private static void Paint(bool on)
        {
            string png = on ? "emotionsts3_tab_on" : "emotionsts3_tab";
            if (sTabShown == png) return;
            sTabShown = png;
            EmotionHud.SetBackground(sTab, png);
        }

        private static void OnTab(WindowBase sender, UIMouseEventArgs args)
        {
            try
            {
                if (args.MouseKey != MouseKeys.kMouseLeft || sOpen || sPanel == null) return;
                SimDescription d = Current();
                if (d == null) return;
                args.Handled = true;
                Enter(d);
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void OnTheirTab(Button tab)
        {
            try
            {
                if (!sOpen || sPanel == null) return;
                Leave(false);
                sPanel.OnTabClick(tab, null);
                foreach (Button b in sTabs) b.Selected = b.ID == tab.ID;
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Enter(SimDescription d)
        {
            sPanel.OnTabClick(sTabs[1], null); // la fenetre du coeur, a sa taille habituelle
            Window voices = sPanel.mVoicesWindow;
            sPanel.mWindowFavoriteFood.Visible = sPanel.mWindowFavoriteMusic.Visible = sPanel.mWindowFavoriteColor.Visible = false;
            Rect all = Place(voices, sPanel), color = Place(sPanel.mButtonFavoriteColor, sPanel), slider = Place(sPanel.mPitchSlider, sPanel);
            float top = color.TopLeft.y - 38f; // le titre "Preferences" ; au-dessus, le titre du panneau reste
            if (sBoard == null) sBoard = new TasteBoard(voices, slider.TopLeft.x - 48f - all.TopLeft.x, top + 6f - all.TopLeft.y, EmotionText.Get("CasButton"));
            else sBoard.Hide();
            sOpen = true;
            PutAway(voices, top, 4);
            sPanel.UpdatePanelHeight(); // la biographie ouverte agrandissait le panneau
            sBoard.Show(d);
            foreach (Button b in sTabs) b.Selected = false;
            Paint(true);
        }

        // Cache ce qui est sous top. Une fenetre a cheval, comme un fond, reste, et on regarde son contenu.
        private static void PutAway(WindowBase parent, float top, int depth)
        {
            List<WindowBase> children = new List<WindowBase>();
            for (uint i = 0; i < 300; i++)
            {
                WindowBase child = parent.GetChildByIndex(i);
                if (child == null) break;
                children.Add(child);
            }
            foreach (WindowBase child in children)
            {
                if (!child.Visible) continue; // notre page est encore cachee, donc jamais prise
                Rect r = Place(child, sPanel);
                if (Below(r, top) == 1) { sHidden.Add(child); child.Visible = false; }
                else if (Below(r, top) == 0 && depth > 0) PutAway(child, top, depth - 1);
            }
        }

        // 1 : dessous, a cacher. -1 : dessus. 0 : a cheval.
        public static int Below(Rect r, float top)
        {
            if (r.BottomRight.y <= top) return -1;
            if (r.TopLeft.y >= top) return 1;
            if (r.Height > 60f) return 0;
            return (r.TopLeft.y + r.BottomRight.y) / 2f >= top ? 1 : -1; // petit element : selon son milieu
        }

        private static void PutBack()
        {
            foreach (WindowBase w in sHidden) w.Visible = true;
            sHidden.Clear();
        }

        // home : revenir a l'onglet du coeur, dont on occupait la fenetre.
        private static void Leave(bool home)
        {
            sOpen = false;
            sBoard.Hide();
            PutBack();
            Paint(false);
            if (home) sTabs[1].Selected = true;
            sPanel.UpdatePanelHeight();
        }
    }
}
