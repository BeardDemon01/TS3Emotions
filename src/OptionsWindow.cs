using System;
using Sims3.Gameplay;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // La fenetre des reglages du mod, ouverte par son unique ligne du menu "..." (GameMenus).
    // Ces choix sont gardes dans la sauvegarde. Rien ne change avant la coche ; la croix annule.
    // Si elle ne peut pas s'ouvrir, les reglages reviennent un par un dans le menu "..." pour la session.
    // Images : tools/make_option_icons.py.
    public static class OptionsWindow
    {
        private const float kFrameWidth = 610f, kFrameHeight = 578f;
        private const float kLeft = 34f, kWidth = 542f, kLabelX = 30f, kFirst = 68f;

        private class Mark { public Text Box; public string Off, On; public bool Shown; }
        private delegate void Clicked();

        private static Layout sLayout;
        private static Text sRoot, sInfo;
        private static Mark[] sPaceMarks;
        private static Mark sBookMark, sHardMark, sSwitchMark;
        private static int sPace;                        // choix en attente de validation
        private static bool sBook, sHard, sSwitch;

        // Vrai si la fenetre n'a pas pu s'ouvrir.
        public static bool Failed;

        // Nouveau monde : l'ancienne fenetre n'existe plus.
        public static void Reset() { Forget(); Failed = false; }

        private static void Forget()
        {
            sLayout = null; sRoot = null; sInfo = null;
            sPaceMarks = null; sBookMark = null; sHardMark = null; sSwitchMark = null;
        }

        public static void Close()
        {
            Layout layout = sLayout;
            Text root = sRoot;
            Forget();
            TastePanel.Shut(layout, root);
        }

        private static void Fail(Exception ex)
        {
            Failed = true;
            Close();
            Main.Error(ex);
        }

        // Appele a chaque image : se ferme si le joueur change de mode ou d'ecran.
        public static void Refresh()
        {
            if (sRoot != null && (CASPuck.Instance != null || !GameStates.IsLiveState)) Close();
        }

        public static void Open()
        {
            try
            {
                TastePanel.Close();
                GrowthWindow.Close();
                Close();
                sPace = Store.sPace;
                sBook = !Store.sNoBook;
                sHard = !Store.sNoHardship;
                sSwitch = false;
                sRoot = TastePanel.Frame(UICategory.NewHUD, "emotionsts3_opt_panel", kFrameWidth, kFrameHeight, out sLayout);
                if (sRoot == null) throw new InvalidOperationException("Options window: no window");
                Build();
                sRoot.MoveToFront();
            }
            catch (Exception ex) { Fail(ex); }
        }

        // ----- Page -----

        private static void Build()
        {
            Text title = Label(EmotionText.Get("OptTitle"), 0f, 23f, kWidth);
            title.Position = new Vector2((float)Math.Round((kFrameWidth - title.Area.Width) / 2f), title.Position.y);

            float y = kFirst;
            if (!Store.sDisabled)
            {
                Heading("OptPace", y);
                sPaceMarks = new Mark[EmotionMenu.Paces.Length];
                for (int i = 0; i < sPaceMarks.Length; i++)
                {
                    int pace = (int)EmotionMenu.Paces[i];
                    sPaceMarks[i] = Choice("emotionsts3_opt_radio", EmotionMenu.PaceName((Pace)pace), i * 136f, y + 46f, 134f, delegate { sPace = pace; });
                }
                sInfo = Label("", 0f, 0f, kWidth);
                y += 134f;
                if (Main.kMemoryBook)
                {
                    Heading("OptBook", y);
                    if (MemoryBook.GameAllows) sBookMark = Choice("emotionsts3_opt_check", EmotionText.Get("OptWrite"), 0f, y + 46f, kWidth, delegate { sBook = !sBook; });
                    else Under(Label("", 0f, 0f, kWidth), EmotionText.Get("BookOff"), y + 30f);
                    y += 92f;
                }
                if (Main.kHardship)
                {
                    Heading("OptHard", y);
                    sHardMark = Choice("emotionsts3_opt_check", EmotionText.Get("OptHardOn"), 0f, y + 46f, kWidth, delegate { sHard = !sHard; });
                    y += 92f;
                }
            }
            Heading(Store.sDisabled ? "OptOff" : "OptRemove", y);
            sSwitchMark = Choice("emotionsts3_opt_check", EmotionText.Get(Store.sDisabled ? "OptEnable" : "OptErase"), 0f, y + 46f, kWidth, delegate { sSwitch = !sSwitch; });
            if (!Store.sDisabled) Under(Label("", 0f, 0f, kWidth), EmotionText.Get("OptEraseInfo"), y + 66f);

            Button("emotionsts3_opt_cancel", kFrameWidth - 92f, kFrameHeight - 40f, 28f, "Cancel", Close);
            Button("emotionsts3_opt_ok", kFrameWidth - 60f, kFrameHeight - 50f, 42f, "OptOk", Accept);
            Show();
        }

        private static void Button(string png, float x, float y, float size, string tip, Clicked action)
        {
            Text t = EmotionHud.CreateShown(sRoot);
            t.Caption = "";
            EmotionHud.SetBackground(t, png);
            t.Area = EmotionHud.Box(x, y, size, size);
            t.TooltipText = EmotionText.Get(tip);
            Listen(t, action);
        }

        private static Text Label(string caption, float x, float middle, float width)
        {
            Text t = TasteBoard.Style(EmotionHud.CreateShown(sRoot), false);
            t.TextColor = new Color(0xFF0B236D); // celle des options du jeu
            Rect box = TasteBoard.Fit(t, caption, width);
            t.Area = EmotionHud.Box(kLeft + x, (float)Math.Round(middle - box.Height / 2f), box.Width + 1f, box.Height);
            return t;
        }

        // Texte sur plusieurs lignes, pose sous top.
        private static void Under(Text t, string caption, float top)
        {
            Rect box = TasteBoard.Fit(t, caption, kWidth);
            t.Area = EmotionHud.Box(kLeft, top, box.Width + 1f, box.Height);
        }

        private static void Heading(string key, float middle)
        {
            Label(EmotionText.Get(key), 0f, middle, kWidth);
            Text line = EmotionHud.CreateShown(sRoot);
            line.Caption = "";
            EmotionHud.SetBackground(line, "emotionsts3_opt_line");
            line.Area = EmotionHud.Box(kLeft, middle + 11f, kWidth, 3f);
        }

        // La case et son nom repondent tous deux au clic.
        private static Mark Choice(string png, string caption, float x, float middle, float width, Clicked action)
        {
            Mark m = new Mark();
            m.Off = png;
            m.On = png + "_on";
            m.Box = EmotionHud.CreateShown(sRoot);
            m.Box.Caption = "";
            EmotionHud.SetBackground(m.Box, m.Off);
            m.Box.Area = EmotionHud.Box(kLeft + x, middle - 13f, 26f, 26f);
            Listen(m.Box, action);
            Listen(Label(caption, x + kLabelX, middle + 1f, width - kLabelX), action);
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
                    if (sRoot != null) Show();
                }
                catch (Exception ex) { Fail(ex); }
            };
        }

        private static void Show()
        {
            for (int i = 0; sPaceMarks != null && i < sPaceMarks.Length; i++) Set(sPaceMarks[i], sPace == (int)EmotionMenu.Paces[i]);
            if (sInfo != null) Under(sInfo, EmotionText.Get("PaceInfo" + (Pace)sPace), kFirst + 66f);
            Set(sBookMark, sBook);
            Set(sHardMark, sHard);
            Set(sSwitchMark, sSwitch);
        }

        private static void Set(Mark m, bool on)
        {
            if (m == null || m.Shown == on) return;
            m.Shown = on;
            EmotionHud.SetBackground(m.Box, on ? m.On : m.Off);
        }

        // ----- Validation -----

        private static void Accept()
        {
            int pace = sPace;
            bool book = sBook, hard = sHard, toggle = sSwitch;
            Close();
            // Les questions s'ouvrent dans leur propre tache, jamais dans un clic.
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { if (GameStates.IsLiveState) Apply(pace, book, hard, toggle); }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }

        public static void Apply(int pace, bool book, bool hard, bool toggle)
        {
            if (toggle)
            {
                bool off = Store.sDisabled;
                EmotionMenu.Toggle();
                if (off || Store.sDisabled) return;
            }
            if (Store.sDisabled) return;
            Store.sPace = pace;
            Store.sNoHardship = !hard;
            if (book == Store.sNoBook) EmotionMenu.ToggleBook();
        }
    }
}
