using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // Un onglet "Emotions" dans la fenetre Options du jeu, avec les reglages gardes dans la sauvegarde.
    // Cette fenetre contient trois onglets pour les saisons et la lune, et n'en montre jamais plus d'un : on emprunte l'un des autres.
    // Aucune disposition (LAYO) n'est remplacee. La page du mod se pose a la place de celles du jeu.
    // Comme pour le reste de la fenetre, rien ne change avant le bouton de validation.
    // Une erreur ici remet les reglages dans le menu "..." pour la session (GameMenus).
    public static class OptionsTab
    {
        private const float kWidth = 562f, kHeight = 524f, kLabelX = 30f;
        private const float kTitle = 13f;                // milieu du titre, depuis le haut de la page
        private const float kToDefaults = 512f;          // du titre au milieu du bouton "Par defaut" des pages du jeu

        private class Mark { public Text Box; public string Off, On; public bool Shown; }
        private delegate void Clicked();

        private static OptionsDialog sDialog;
        private static TabControl sTab;
        private static uint sBack;                       // onglet du jeu a rouvrir la prochaine fois
        private static Text sRoot, sInfo;
        private static Text sTitleModel, sHeadModel, sLabelModel;
        private static Mark[] sPaceMarks;
        private static Mark sBookMark, sSwitchMark;
        private static int sPace;                        // choix en attente de validation
        private static bool sBook, sSwitch;

        // Vrai si l'onglet n'a pas pu s'ajouter.
        public static bool Failed;

        public static void Reset() { Forget(); Failed = false; }

        private static void Forget()
        {
            sDialog = null; sTab = null; sRoot = null; sInfo = null;
            sTitleModel = null; sHeadModel = null; sLabelModel = null;
            sPaceMarks = null; sBookMark = null; sSwitchMark = null;
        }

        // Appele a chaque image par GameMenus. Le jeu detruit notre page avec sa fenetre.
        public static void Refresh()
        {
            OptionsDialog dialog = OptionsDialog.sDialog;
            if ((object)dialog == (object)sDialog) return;
            Forget();
            sDialog = dialog;
            if (dialog == null || Failed || CASPuck.Instance != null || !GameStates.IsLiveState) return;
            try { Create(dialog); }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Fail(Exception ex)
        {
            Failed = true;
            try { if (sRoot != null) sRoot.Visible = false; } catch (Exception) { }
            try { if (sTab != null) sTab.Visible = false; } catch (Exception) { }
            sTab = null;
            Main.Error(ex);
        }

        // ----- Onglet -----

        private static void Create(OptionsDialog dialog)
        {
            if (dialog.mModalDialogWindow == null) return; // fenetre deja refermee
            TabContainer tabs = dialog.mModalDialogWindow.GetChildByID((uint)OptionsDialog.ControlIDs.TabContainer, true) as TabContainer;
            Button ok = dialog.mModalDialogWindow.GetChildByID((uint)OptionsDialog.ControlIDs.OkButton, true) as Button;
            TabControl tab = tabs == null || tabs.mTabs == null ? null : Spare(tabs);
            if (tab == null || ok == null || dialog.mGraphicsWindow == null || dialog.mSeasonWindow == null) throw new InvalidOperationException("Options tab: no place for it");

            sPace = Store.sPace;
            sBook = !Store.sNoBook;
            sSwitch = false;
            sBack = (uint)OptionsDialog.mSelectedTab;
            Build(dialog);

            // A droite de tous les autres.
            tabs.mTabs.Remove(tab);
            if (tabs.LeftToRight) tabs.mTabs.Add(tab); else tabs.mTabs.Insert(0, tab);
            sTab = tab;
            tab.Panel = null;
            tab.Icon = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("emotionsts3_opt_icon", 0));
            tab.Button.TooltipText = EmotionText.Get("OptTitle");
            tab.Button.Enabled = true;
            tab.Visible = true;
            int shown = 0;
            foreach (TabControl t in tabs.mTabs) if (t != null && t.Visible) shown++;
            tabs.mTabCount = shown; // sert a serrer les onglets si la place manque
            tabs.TabSelect += new TabContainer.TabSelectHandler(OnSelect); // apres celui du jeu
            ok.Click += new UIEventHandler<UIButtonClickEventArgs>(OnOk);
            tabs.ArrangeTabs();
        }

        private static TabControl Spare(TabContainer tabs)
        {
            foreach (OptionsDialog.ControlIDs id in new OptionsDialog.ControlIDs[] { OptionsDialog.ControlIDs.EnvironmentTab, OptionsDialog.ControlIDs.SeasonsTab, OptionsDialog.ControlIDs.SeasonsEnvironmentTab })
            {
                TabControl tab = tabs.GetChildByID((uint)id, true) as TabControl;
                if (tab != null && !tab.Visible && tab.Button != null) return tab;
            }
            return null;
        }

        private static void OnSelect(TabControl before, TabControl now)
        {
            try
            {
                if (sTab == null || sRoot == null || now == null) return;
                bool ours = now == sTab;
                if (ours)
                {
                    sDialog.mSeasonWindow.Visible = false; // le jeu croit ouvrir la page des saisons
                    // Ailleurs (menu principal, CAS), cet onglet reste cache : ne pas y rouvrir la fenetre.
                    OptionsDialog.mSelectedTab = (OptionsDialog.ControlIDs)sBack;
                }
                else sBack = now.ID;
                sRoot.Visible = ours;
                if (ours) sRoot.MoveToFront();
            }
            catch (Exception ex) { Fail(ex); }
        }

        // ----- Page -----

        private static void Build(OptionsDialog dialog)
        {
            Window page = dialog.mGraphicsWindow;
            WindowBase parent = page.Parent;
            Rect all = page.Area;
            float middle = (all.TopLeft.x + all.BottomRight.x) / 2f, top = all.TopLeft.y;
            if (dialog.mGraphicsRestoreDefaultsButton != null)
            {
                Rect defaults = CasTastes.Place(dialog.mGraphicsRestoreDefaultsButton, parent);
                middle = (defaults.TopLeft.x + defaults.BottomRight.x) / 2f;
                top = Math.Max(top, (defaults.TopLeft.y + defaults.BottomRight.y) / 2f - kToDefaults - kTitle);
            }
            FindModels(page, dialog.mGraphicEffectsText);

            sRoot = EmotionHud.Create(parent);
            if (sRoot == null) throw new InvalidOperationException("Options tab: no window");
            sRoot.Visible = false;
            sRoot.Caption = "";
            EmotionHud.SetBackground(sRoot, "emotionsts3_empty");
            sRoot.IgnoreMouse = false;
            sRoot.Area = EmotionHud.Box((float)Math.Round(middle - kWidth / 2f), (float)Math.Round(top), kWidth, kHeight);

            Text title = Label(sTitleModel, EmotionText.Get("OptTitle"), 0f, kTitle, kWidth);
            title.Position = new Vector2((float)Math.Round((kWidth - title.Area.Width) / 2f), title.Position.y);
            if (sTitleModel == null) title.TextColor = new Color(0xFFEBFAFF);

            float y = 46f;
            if (!Store.sDisabled)
            {
                Heading("OptPace", y);
                sPaceMarks = new Mark[EmotionMenu.Paces.Length];
                for (int i = 0; i < sPaceMarks.Length; i++)
                {
                    int pace = (int)EmotionMenu.Paces[i];
                    sPaceMarks[i] = Choice("emotionsts3_opt_radio", EmotionMenu.PaceName((Pace)pace), i * 140f, y + 46f, 138f, delegate { sPace = pace; });
                }
                sInfo = Label(sLabelModel, "", 0f, 0f, kWidth);
                y += 158f;
                if (Main.kMemoryBook)
                {
                    Heading("OptBook", y);
                    sBookMark = MemoryBook.GameAllows ? Choice("emotionsts3_opt_check", EmotionText.Get("OptWrite"), 0f, y + 46f, kWidth, delegate { sBook = !sBook; }) : null;
                    if (sBookMark == null) Under(Label(sLabelModel, "", 0f, 0f, kWidth), EmotionText.Get("BookOff"), y + 30f);
                    y += 104f;
                }
            }
            Heading(Store.sDisabled ? "OptOff" : "OptRemove", y);
            sSwitchMark = Choice("emotionsts3_opt_check", EmotionText.Get(Store.sDisabled ? "OptEnable" : "OptErase"), 0f, y + 46f, kWidth, delegate { sSwitch = !sSwitch; });
            if (!Store.sDisabled) Under(Label(sLabelModel, "", 0f, 0f, kWidth), EmotionText.Get("OptEraseInfo"), y + 66f);
            Show();
        }

        // Le titre et la premiere section de la page des graphismes, pour reprendre leur police et leur couleur.
        private static void FindModels(Window page, Text label)
        {
            sLabelModel = label;
            List<Text> texts = new List<Text>();
            Collect(page, texts, 4);
            texts.Sort(delegate(Text a, Text b) { return CasTastes.Place(a, page).TopLeft.y.CompareTo(CasTastes.Place(b, page).TopLeft.y); });
            if (texts.Count < 2) return;
            sTitleModel = texts[0];
            sHeadModel = texts[1];
        }

        private static void Collect(WindowBase parent, List<Text> found, int depth)
        {
            for (uint i = 0; i < 300; i++)
            {
                WindowBase child = parent.GetChildByIndex(i);
                if (child == null) return;
                if (!child.Visible || child is Button || child is ComboBox) continue;
                Text text = child as Text;
                if (text != null && !string.IsNullOrEmpty(text.Caption)) found.Add(text);
                else if (depth > 0) Collect(child, found, depth - 1);
            }
        }

        private static Text Label(Text model, string caption, float x, float middle, float width)
        {
            Text t = TasteBoard.Style(EmotionHud.Create(sRoot), false);
            t.TextColor = new Color(0xFF0B236D); // celle des textes de la fenetre
            if (model != null)
            {
                t.TextStyle = model.TextStyle;
                t.TextColor = model.TextColor;
            }
            Rect box = TasteBoard.Fit(t, caption, width);
            t.Area = EmotionHud.Box(x, (float)Math.Round(middle - box.Height / 2f), box.Width + 1f, box.Height);
            return t;
        }

        // Texte sur plusieurs lignes, pose sous top.
        private static void Under(Text t, string caption, float top)
        {
            Rect box = TasteBoard.Fit(t, caption, kWidth);
            t.Area = EmotionHud.Box(0f, top, box.Width + 1f, box.Height);
        }

        private static void Heading(string key, float middle)
        {
            Label(sHeadModel, EmotionText.Get(key), 0f, middle, kWidth);
            Text line = EmotionHud.Create(sRoot);
            line.Caption = "";
            EmotionHud.SetBackground(line, "emotionsts3_opt_line");
            line.Area = EmotionHud.Box(0f, middle + 11f, kWidth, 3f);
        }

        // La case et son nom repondent tous deux au clic.
        private static Mark Choice(string png, string caption, float x, float middle, float width, Clicked action)
        {
            Mark m = new Mark();
            m.Off = png;
            m.On = png + "_on";
            m.Box = EmotionHud.Create(sRoot);
            m.Box.Caption = "";
            EmotionHud.SetBackground(m.Box, m.Off);
            m.Box.Area = EmotionHud.Box(x, middle - 13f, 26f, 26f);
            Listen(m.Box, action);
            Listen(Label(sLabelModel, caption, x + kLabelX, middle + 1f, width - kLabelX), action);
            return m;
        }

        private static void Listen(Text t, Clicked action)
        {
            t.IgnoreMouse = false;
            t.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args)
            {
                try
                {
                    if (args.MouseKey != MouseKeys.kMouseLeft) return;
                    args.Handled = true;
                    action();
                    Show();
                }
                catch (Exception ex) { Fail(ex); }
            };
        }

        private static void Show()
        {
            for (int i = 0; sPaceMarks != null && i < sPaceMarks.Length; i++) Set(sPaceMarks[i], sPace == (int)EmotionMenu.Paces[i]);
            if (sInfo != null) Under(sInfo, EmotionText.Get("PaceInfo" + (Pace)sPace), 46f + 66f);
            Set(sBookMark, sBook);
            Set(sSwitchMark, sSwitch);
        }

        private static void Set(Mark m, bool on)
        {
            if (m == null || m.Shown == on) return;
            m.Shown = on;
            EmotionHud.SetBackground(m.Box, on ? m.On : m.Off);
        }

        // ----- Validation -----

        // Le jeu vient d'appliquer ses options et de fermer la fenetre : ne plus toucher a la page.
        private static void OnOk(WindowBase sender, UIButtonClickEventArgs args)
        {
            if (sTab == null) return;
            int pace = sPace;
            bool book = sBook, toggle = sSwitch;
            sTab = null;
            try
            {
                // Les questions s'ouvrent dans leur propre tache, jamais dans un clic.
                Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
                {
                    try { Apply(pace, book, toggle); }
                    catch (Exception ex) { Main.Error(ex); }
                }));
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        public static void Apply(int pace, bool book, bool toggle)
        {
            if (toggle)
            {
                bool off = Store.sDisabled;
                EmotionMenu.Toggle();
                if (off || Store.sDisabled) return;
            }
            if (Store.sDisabled) return;
            Store.sPace = pace;
            if (book == Store.sNoBook) EmotionMenu.ToggleBook();
        }
    }
}
