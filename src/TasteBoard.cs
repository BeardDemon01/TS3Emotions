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
    // La page des attirances. En haut, trois sections titrees : ce qui plait, ce qui refroidit, l'orientation.
    // Dessous, de quoi changer la case choisie : cinq categories en icones, le nom de celle qui est ouverte, puis ses criteres et leur nom.
    // La meme sert dans l'onglet du CAS et dans la fenetre en jeu. En jeu, elle montre seulement les choix : les noms sous les cases, et un message. Tailles des images : tools/make_taste_icons.py.
    public class TasteBoard
    {
        public const float Width = 268f, Height = 322f;
        private const float kGap = 22f; // en jeu, la place des noms entre les deux rangees
        private const float kCell = 44f, kIcon = 32f, kBadge = 16f, kStepX = 52f, kNameX = 54f, kNameY = 60f, kRight = 160f;
        private const float kGrid = 202f;
        private const int kCells = 10, kColumns = 5, kNext = -2, kOrientation = TasteRules.Slots;

        private class Cell { public Text Slot, Icon, Badge, Name; public int Value; }
        private delegate void Clicked();

        private readonly WindowBase mParent;
        private readonly float mX, mY;
        private readonly bool mReadOnly;
        private Text mStyle, mNote;
        private readonly List<Text> mAll = new List<Text>();
        private readonly Cell[] mTop = new Cell[kOrientation + 1], mCells = new Cell[kCells];
        private readonly Text[] mGroups = new Text[TasteRules.OtherGroup + 1], mGroupIcons = new Text[TasteRules.OtherGroup + 1];
        private Text mGroupName, mHeadOne, mLineOne, mHeadTwo, mLineTwo;
        private SimDescription mSim;
        private int mSlot, mGroup, mPage;
        // Ce qui est affiche a l'ecran : des champs a comparer, plutot qu'une cle a refabriquer a chaque image.
        private bool mShownAny, mTeen;
        private int mShownSlot, mShownGroup, mShownPage, mShownOne, mShownTwo, mShownThree, mShownFour, mShownOff, mShownOffTwo, mShownAttracted, mShownLove;

        // Tout est cree cache : Show l'affiche.
        public TasteBoard(WindowBase parent, float x, float y, bool readOnly)
        {
            mParent = parent; mX = x; mY = y; mReadOnly = readOnly;
            float gap = readOnly ? kGap : 0f;
            if (readOnly) mSlot = -1;
            Heading("PickLikes", 0f, 9f);
            Picture("emotionsts3_line", 0f, 20f, Width, 3f);
            Text dice = Picture("emotionsts3_dice", Width - 22f, -4f, 22f, 22f);
            if (!readOnly) Listen(dice, Shuffle);
            dice.TooltipText = EmotionText.Get("PickRandom");
            if (readOnly) mAll.Remove(dice); // jamais affiche
            Heading("PickOff", 0f, 82f + gap);
            Picture("emotionsts3_line_off", 0f, 93f + gap, 144f, 3f);
            bool orient = readOnly || !BetterCas.Present; // avec Better CAS, l'orientation se choisit chez lui
            if (orient)
            {
                Heading("HeadOrientation", kRight, 82f + gap);
                Picture("emotionsts3_line_orient", kRight, 93f + gap, Width - kRight, 3f);
            }
            for (int i = 0; i <= (orient ? kOrientation : kOrientation - 1); i++)
            {
                int slot = i;
                mTop[i] = NewCell(readOnly ? null : (Clicked)delegate { mSlot = slot; if (slot < kOrientation) ShowGroupOf(slot); }, readOnly);
                if (i < TasteRules.Likes) Move(mTop[i], 4f + i * kStepX, 26f);
                else Move(mTop[i], i == kOrientation ? kRight + 4f : 4f + (i - TasteRules.Likes) * kStepX, 99f + gap);
            }
            if (readOnly)
            {
                mStyle = NewLabel(false);
                mNote = NewLabel(false);
                Center(mNote, EmotionText.Get("PickReadOnly"), Width / 2f, 220f, Width);
                Hide();
                return;
            }
            for (int i = 0; i < mGroups.Length; i++)
            {
                int group = i;
                mGroups[i] = Picture("emotionsts3_group", 4f + i * kStepX, 149f, kCell, 28f);
                mGroupIcons[i] = Picture("emotionsts3_group_" + i, 15f + i * kStepX, 152f, 22f, 22f);
                mGroups[i].TooltipText = EmotionText.Get("Group" + i);
                Listen(mGroups[i], delegate { mGroup = group; mPage = 0; });
            }
            mGroupName = NewLabel(true);
            mHeadOne = Heading("PickAttracted", 0f, 160f);
            mLineOne = Picture("emotionsts3_line", 0f, 171f, Width, 3f);
            mHeadTwo = Heading("PickLove", 0f, 246f);
            mLineTwo = Picture("emotionsts3_line", 0f, 257f, Width, 3f);
            for (int i = 0; i < kCells; i++)
            {
                int cell = i;
                mCells[i] = NewCell(delegate { Pick(cell); }, true);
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
            return UiScale.Box((float)Math.Round(mX + x), (float)Math.Round(mY + y), width, height);
        }

        private Text NewLabel(bool heading) { return Style(New(), heading); }

        public static Text Style(Text t, bool heading)
        {
            EmotionHud.SetBackground(t, "emotionsts3_empty");
            t.TextBorder = new Rect(0f, 0f, 0f, 0f);
            t.TextColor = new Color(heading ? 0xFF444FAAu : 0xFF1C2C55u); // couleurs des titres et des textes du panneau
            return t;
        }

        // Taille du texte sur une ligne, ou sur plusieurs s'il depasse la largeur.
        // Pour nos fenetres : largeur et resultat en pixels d'une interface normale, comme UiScale.Box.
        public static Rect Fit(Text t, string caption, float width)
        {
            float s = UiScale.Now;
            Rect real = Measure(t, caption, width * s);
            return s == 1f ? real : EmotionHud.Box(0f, 0f, real.Width / s, real.Height / s);
        }

        // Le meme calcul en pixels de l'ecran, pour un texte pose dans une fenetre du jeu.
        public static Rect Measure(Text t, string caption, float width)
        {
            t.WordWrap = Text.TextWrapModes.kTWOn;
            t.Caption = caption;
            t.Area = EmotionHud.Box(0f, 0f, width, 10f);
            UiScale.FitWidth(t);
            if (t.Area.Width > width) t.Area = EmotionHud.Box(0f, 0f, width, 10f);
            t.AutoSize(true);
            return t.Area;
        }

        // Place selon son milieu : la marge interne du modele n'y change rien.
        private Text Heading(string key, float x, float middle)
        {
            Text t = NewLabel(true);
            Left(t, EmotionText.Get(key), x, middle);
            return t;
        }

        private void Left(Text t, string caption, float x, float middle)
        {
            Rect box = Fit(t, caption, Width - x);
            t.Area = Place(x, middle - box.Height / 2f, box.Width + 1f, box.Height);
        }

        private void Center(Text t, string caption, float middleX, float middleY, float width)
        {
            Rect box = Fit(t, caption, width);
            t.Area = Place(middleX - box.Width / 2f, middleY - box.Height / 2f, box.Width + 1f, box.Height);
        }

        private Cell NewCell(Clicked action, bool named)
        {
            Cell c = new Cell();
            c.Slot = Picture("emotionsts3_slot", 0f, 0f, kCell, kCell);
            c.Icon = Picture("emotionsts3_empty", 0f, 0f, kIcon, kIcon);
            c.Badge = Picture("emotionsts3_empty", 0f, 0f, kBadge, kBadge);
            if (named) c.Name = NewLabel(false);
            if (action != null) Listen(c.Slot, action); // ce qui est pose dessus laisse passer la souris
            else c.Slot.IgnoreMouse = false; // pour l'infobulle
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
                    mShownAny = false;
                    Show(mSim);
                }
                catch (Exception ex) { Main.Error(ex); }
            };
        }

        private static void See(Text t, bool visible) { if (t != null && t.Visible != visible) t.Visible = visible; }
        private static void See(Cell c, bool visible) { See(c.Slot, visible); See(c.Icon, visible); See(c.Badge, visible); See(c.Name, visible); }

        public void Hide()
        {
            mSim = null;
            mShownAny = false;
            foreach (Text t in mAll) See(t, false);
        }

        // ----- Contenu -----

        public static string TasteIcon(int taste)
        {
            CustomTaste c = CustomTastes.Find(taste);
            return c == null ? "emotionsts3_taste_" + (taste < 0 ? "none" : taste.ToString()) : c.Icon == null ? kCustomIcon : c.Icon;
        }

        private const string kCustomIcon = "emotionsts3_taste_custom"; // attirance d'un autre mod, sans image

        private static string ShortName(int taste)
        {
            CustomTaste c = CustomTastes.Find(taste);
            return c == null ? EmotionText.Get(taste < 0 ? "ShortNone" : "Short" + taste) : c.Short;
        }

        public void Show(SimDescription d)
        {
            SimState s = Tastes.StateOf(d);
            int[] now = Tastes.Of(d);
            bool teen = Tastes.Young(d);
            int attracted = (int)Orientation.Shown(d, s), love = (int)Orientation.StyleOf(s);
            // Rien n'a bouge : ne rien refaire. Un tirage non choisi ne change pas non plus : il ne depend que du numero du Sim.
            if (mShownAny && mSim == d && teen == mTeen && mSlot == mShownSlot && mGroup == mShownGroup && mPage == mShownPage
                && now[0] == mShownOne && now[1] == mShownTwo && now[2] == mShownThree && now[3] == mShownFour
                && now[4] == mShownOff && now[5] == mShownOffTwo && attracted == mShownAttracted && love == mShownLove) return;
            if (mSim == null) foreach (Text t in mAll) See(t, true);
            mSim = d;
            mShownAny = true;
            mTeen = teen;
            if (mTeen && (mGroup < 3 || mGroup == TasteRules.OtherGroup)) { mGroup = 3; mPage = 0; }
            List<TastePage> pages = CustomTastes.Pages(mGroup, !mTeen);
            if (mPage >= pages.Count) mPage = 0;
            mShownSlot = mSlot; mShownGroup = mGroup; mShownPage = mPage;
            mShownOne = now[0]; mShownTwo = now[1]; mShownThree = now[2]; mShownFour = now[3];
            mShownOff = now[4]; mShownOffTwo = now[5];
            mShownAttracted = attracted; mShownLove = love;

            for (int i = 0; i < kOrientation; i++) Fill(mTop[i], TasteIcon(now[i]), mSlot == i, EmotionText.Get(i >= TasteRules.Likes ? "CasOff" : "CasLike", Tastes.Name(now[i])));
            if (mTop[kOrientation] != null) Fill(mTop[kOrientation], "emotionsts3_orient_" + attracted, mSlot == kOrientation, EmotionText.Get("OrientationNow", Orientation.Describe(d, s)));
            foreach (Cell c in mTop) if (c != null) See(c.Badge, false); // les titres suffisent

            if (mReadOnly)
            {
                for (int i = 0; i <= kOrientation; i++)
                {
                    Rect r = mTop[i].Slot.Area;
                    Center(mTop[i].Name, i < kOrientation ? ShortName(now[i]) : EmotionText.Get((mTeen ? "TeenShort" : "ShortAttracted") + attracted), r.TopLeft.x / UiScale.Now - mX + kCell / 2f, r.TopLeft.y / UiScale.Now - mY + kCell + 7f, kNameX);
                }
                // La facon d'aimer n'a pas de case : ecrite quand elle change quelque chose.
                See(mStyle, !mTeen && Orientation.StyleOf(s) != LoveStyle.Full && attracted != (int)Attracted.Nobody);
                if (mStyle.Visible) Center(mStyle, Orientation.Describe(s), Width / 2f, 187f + kGap / 2f, Width);
                return;
            }

            bool tastes = mSlot != kOrientation, styles = !tastes && !mTeen && attracted != (int)Attracted.Nobody;
            bool more = !mTeen && CustomTastes.HasCategories; // une sixieme categorie : les boutons se serrent
            float first = more ? 0f : 4f, step = more ? (Width - kCell) / TasteRules.OtherGroup : kStepX;
            for (int i = 0; i < mGroups.Length; i++)
            {
                int at = i == TasteRules.OtherGroup && !more ? -1 : mTeen ? i - 3 : i; // un ado n'a que caractere et talents
                See(mGroups[i], tastes && at >= 0);
                See(mGroupIcons[i], tastes && at >= 0);
                if (at >= 0)
                {
                    mGroups[i].Area = Place(first + at * step, 149f, kCell, 28f);
                    mGroupIcons[i].Area = Place(first + 11f + at * step, 152f, 22f, 22f);
                }
                if (tastes) EmotionHud.SetBackground(mGroups[i], i == mGroup ? "emotionsts3_group_on" : "emotionsts3_group");
            }
            See(mGroupName, tastes);
            if (tastes) Left(mGroupName, pages.Count == 0 ? EmotionText.Get("Group" + mGroup) : pages[mPage].Title, 0f, 189f);
            See(mHeadOne, !tastes);
            See(mLineOne, !tastes);
            See(mHeadTwo, styles);
            See(mLineTwo, styles);

            int used = 0;
            if (tastes)
            {
                PutTaste(used++, -1, now);
                if (pages.Count > 0) foreach (int taste in pages[mPage].Tastes) if (!mTeen || TasteRules.ForTeen(taste)) PutTaste(used++, taste, now);
                if (pages.Count > 1)
                {
                    for (; used < kCells - 1; used++) See(mCells[used], false);
                    Put(used++, kNext, 26f + (kColumns - 1) * kNameX, kGrid + kNameY, kNameX, "emotionsts3_taste_more", false, EmotionText.Get("GroupMore"), pages[(mPage + 1) % pages.Count].Title, null);
                }
            }
            else
            {
                for (int i = 0; i < 5; i++) Put(used++, i, 26f + i * 54f, 177f, 54f, "emotionsts3_orient_" + i, i == attracted, EmotionText.Get((mTeen ? "TeenShort" : "ShortAttracted") + i), mTeen ? EmotionText.Get("TeenAttracted" + i) : EmotionText.Get("Attracted" + i) + "\n" + EmotionText.Get("AttractedTip" + i), null);
                for (int i = 0; styles && i < 3; i++) Put(used++, 10 + i, 44f + i * 90f, 263f, 90f, "emotionsts3_love_" + i, i == love, EmotionText.Get("Love" + i), EmotionText.Get("LoveTip" + i), null);
            }
            for (; used < kCells; used++) See(mCells[used], false);
        }

        private static void Fill(Cell c, string png, bool on, string tip)
        {
            EmotionHud.SetBackground(c.Slot, on ? "emotionsts3_slot_on" : "emotionsts3_slot");
            if (!EmotionHud.SetBackground(c.Icon, png)) EmotionHud.SetBackground(c.Icon, kCustomIcon); // image absente du mod qui l'annonce
            c.Slot.TooltipText = tip;
        }

        private void PutTaste(int cell, int taste, int[] now)
        {
            int at = taste < 0 ? -1 : Array.IndexOf(now, taste);
            string badge = at < 0 ? null : at < TasteRules.Likes ? "emotionsts3_badge_like" : "emotionsts3_badge_off";
            Put(cell, taste, 26f + cell % kColumns * kNameX, kGrid + cell / kColumns * kNameY, kNameX, TasteIcon(taste), taste == now[mSlot], ShortName(taste), Tastes.Name(taste), badge);
        }

        private void Put(int cell, int value, float middle, float top, float width, string png, bool on, string name, string tip, string badge)
        {
            Cell c = mCells[cell];
            c.Value = value;
            Move(c, middle - kCell / 2f, top);
            Center(c.Name, name, middle, top + kCell + 7f, width);
            Fill(c, png, on, tip);
            See(c, true);
            See(c.Badge, badge != null);
            if (badge != null) EmotionHud.SetBackground(c.Badge, badge);
        }

        // ----- Choix -----

        // Ouvre la categorie de ce qui est deja choisi.
        private void ShowGroupOf(int slot)
        {
            int taste = Tastes.Of(mSim)[slot];
            CustomTaste c = CustomTastes.Find(taste);
            int group = c == null ? TasteRules.GroupOf(taste) : c.Group;
            if (group < 0) return;
            mGroup = group;
            mPage = Math.Max(0, CustomTastes.Pages(group, !mTeen).FindIndex(delegate(TastePage p) { return Array.IndexOf(p.Tastes, taste) >= 0; }));
        }

        private void Pick(int cell)
        {
            if (mCells[cell].Value == kNext) { mPage++; return; } // Show revient a la premiere apres la derniere
            Choose(mSim, mSlot, mCells[cell].Value);
            Changed(mSim);
        }

        private void Shuffle()
        {
            Tastes.Shuffle(mSim);
            Changed(mSim);
        }

        // slot 0 a 5 : un gout ; ensuite, orientation (0 a 4), puis facon d'aimer (10 a 12).
        public static void Choose(SimDescription d, int slot, int value)
        {
            if (slot == kOrientation)
            {
                Tastes.StateOf(d);
                SimState s = Store.Get(d.SimDescriptionId);
                s.TastesRead = true;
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

    // La meme page dans une fenetre : en jeu (plaque de l'emotion) pour voir, depuis le menu "..." du CAS pour choisir.
    public static class TastePanel
    {
        private const float kWidth = 316f, kHeight = 414f, kViewHeight = 330f;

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
                float height = sCas ? kHeight : kViewHeight;
                sRoot = Frame(sCas ? UICategory.CAS : UICategory.NewHUD, "emotionsts3_panel", kWidth, height, out sLayout);
                if (sRoot == null) { Close(); return false; }
                Text title = TasteBoard.Style(EmotionHud.CreateShown(sRoot), false);
                Rect box = TasteBoard.Fit(title, EmotionText.Get("PickTitle", d.FirstName), kWidth - 70f);
                title.Area = UiScale.Box((float)Math.Round((kWidth - box.Width) / 2f), (float)Math.Round(18f - box.Height / 2f), box.Width + 1f, box.Height);
                sBoard = new TasteBoard(sRoot, 24f, 42f, !sCas);
                sBoard.Show(d);

                Text close = EmotionHud.CreateShown(sRoot);
                EmotionHud.SetBackground(close, "emotionsts3_close");
                close.Caption = "";
                close.Area = UiScale.Box(kWidth - 30f, 6f, 24f, 24f);
                close.IgnoreMouse = false;
                close.TooltipText = EmotionText.Get("PickClose");
                close.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; Close(); };
                string seen = d.CreatedSim == null || Tastes.Young(d) ? "" : Tastes.LookText(d.CreatedSim);
                if (seen.Length > 0)
                {
                    Text look = TasteBoard.Style(EmotionHud.CreateShown(sRoot), false);
                    Rect size = TasteBoard.Fit(look, EmotionText.Get("CasLook", d.FirstName, seen), kWidth - 24f);
                    look.Area = UiScale.Box((float)Math.Round((kWidth - size.Width) / 2f), (float)Math.Round(height - 26f - size.Height / 2f), size.Width + 1f, size.Height);
                }
                sSim = d;
                sRoot.MoveToFront();
                return true;
            }
            catch (Exception ex) { Main.Error(ex); Close(); return false; }
        }

        // Une fenetre vide au milieu de l'ecran. Null si elle n'a pas pu s'ouvrir ; layout est alors quand meme a fermer.
        public static Text Frame(UICategory category, string png, float width, float height, out Layout layout)
        {
            layout = UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey(SimpleTextTooltip.kLayoutName, 0), category);
            Text root = layout == null ? null : layout.GetWindowByExportID(SimpleTextTooltip.kTooltipWinExportID) as Text;
            if (root == null || !EmotionHud.SetBackground(root, png)) return null;
            root.Visible = true; // comme la plaque : sans cela, la fenetre peut rester cachee
            root.Caption = "";
            root.ShadeColor = new Color(0xFFFFFFFF);
            root.IgnoreMouse = false; // un clic a cote d'une icone ne doit pas atteindre la ville
            root.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; };
            root.MouseDown += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; };
            Rect screen = UIManager.GetMainWindow().Area;
            width = UiScale.Px(width);
            height = UiScale.Px(height);
            root.Area = EmotionHud.Box((float)Math.Round((screen.Width - width) / 2f), (float)Math.Max(0d, Math.Round((screen.Height - height) / 2f)), width, height);
            return root;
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
            Shut(layout, root);
        }

        public static void Shut(Layout layout, Text root)
        {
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

        // Le Sim en cours de creation ou de modification, des l'adolescence.
        public static SimDescription Current()
        {
            CASLogic cas = CASLogic.Instance;
            if (cas == null || !cas.mActive || !Main.kAttraction || Store.sDisabled || cas.IsEditingMannequin) return null;
            // Miroir et commode travaillent sur une copie : c'est l'original qu'il faut changer.
            SimDescription d = cas.mSimDescEditExisting != null ? cas.mSimDescEditExisting : cas.CurrentSimDescription as SimDescription;
            if (d == null || d.SimDescriptionId == 0 || !d.IsHuman || d.IsEP11Bot) return null;
            CASAgeGenderFlags age = cas.Age;
            return age == CASAgeGenderFlags.Teen || age == CASAgeGenderFlags.YoungAdult || age == CASAgeGenderFlags.Adult || age == CASAgeGenderFlags.Elder ? d : null;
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
            float wide = UiScale.Px(36f), tall = UiScale.Px(38f);
            float x = last.TopLeft.x + UiScale.Px(Main.kCasButtonOffsetX), y = last.TopLeft.y + (last.TopLeft.y - tabs[1].Area.TopLeft.y) + UiScale.Px(Main.kCasButtonOffsetY);
            sTab.Area = EmotionHud.Box((float)Math.Round(x + (last.Width - wide) / 2f), (float)Math.Round(y + (last.Height - tall) / 2f), wide, tall);
            sTab.TooltipText = EmotionText.Get(BetterCas.Present ? "PlateTastesOnly" : "PlateTastes");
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
            float top = color.TopLeft.y - UiScale.Px(38f); // le titre "Preferences" ; au-dessus, le titre du panneau reste
            if (sBoard == null) sBoard = new TasteBoard(voices, (slider.TopLeft.x - all.TopLeft.x) / UiScale.Now - 48f, (top - all.TopLeft.y) / UiScale.Now + 6f, false);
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
            if (r.Height > UiScale.Px(60f)) return 0;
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
