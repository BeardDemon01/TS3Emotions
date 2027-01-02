using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // La fenetre des reglages du mod, ouverte par son unique ligne du menu "..." (GameMenus).
    // Ces choix sont gardes dans la sauvegarde. Rien ne change avant la coche ; la croix annule.
    // Si elle ne peut pas s'ouvrir, les reglages reviennent un par un dans le menu "..." pour la session.
    // Les reglages d'autres mods (CustomSettings) ont leurs pages apres celle du mod, creees quand le joueur y arrive.
    // Images : tools/make_option_icons.py.
    public static class OptionsWindow
    {
        private const float kFrameWidth = 610f, kFrameHeight = 578f;
        private const float kLeft = 34f, kWidth = 542f, kLabelX = 30f, kFirst = 68f, kLast = 508f;

        private class Mark { public Text Box; public string Off, On; public bool Shown; }
        private delegate void Clicked();

        // Les pages d'un mod. La section 0 est la notre.
        private class Section
        {
            public string Mod, Title;
            public bool Built;
            public readonly List<List<Text>> Pages = new List<List<Text>>();
            public readonly List<Clicked> Marks = new List<Clicked>(); // remet les cases et les nombres a jour
        }

        private static List<Section> sSections;
        private static int sSection, sPage;
        private static List<Text> sPart;                 // recoit chaque element cree ; null : commun a toutes les pages
        private static Text sTitle, sWhere;
        private static Dictionary<CustomSetting, string> sChoices; // choix en attente, pour les autres mods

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
            sSections = null; sPart = null; sTitle = null; sWhere = null; sChoices = null; sSection = 0; sPage = 0;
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
            sChoices = new Dictionary<CustomSetting, string>();
            sSections = new List<Section>();
            Section own = new Section();
            own.Title = EmotionText.Get("OptTitle");
            own.Built = true;
            own.Pages.Add(new List<Text>());
            sSections.Add(own);
            if (!Store.sDisabled)
            {
                foreach (string mod in CustomSettings.Mods())
                {
                    Section s = new Section();
                    s.Mod = mod;
                    s.Title = CustomSettings.OfMod(mod)[0].ModName;
                    sSections.Add(s);
                }
            }
            sTitle = Label("", 0f, 23f, kWidth);
            if (sSections.Count > 1)
            {
                Button("emotionsts3_opt_prev", kLeft, kFrameHeight - 40f, 28f, "OptPrev", delegate { Turn(-1); });
                Button("emotionsts3_opt_next", kLeft + 32f, kFrameHeight - 40f, 28f, "OptNext", delegate { Turn(1); });
                sWhere = Label("", 0f, 0f, kWidth);
            }

            sPart = own.Pages[0];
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
            sPart = null;

            Button("emotionsts3_opt_cancel", kFrameWidth - 92f, kFrameHeight - 40f, 28f, "Cancel", Close);
            Button("emotionsts3_opt_ok", kFrameWidth - 60f, kFrameHeight - 50f, 42f, "OptOk", Accept);
            Reveal();
            Show();
        }

        // ----- Pages des autres mods -----

        // La page suivante ou precedente, en passant d'un mod a l'autre, puis en revenant au debut.
        private static void Turn(int way)
        {
            sPage += way;
            if (sPage < 0 || sPage >= sSections[sSection].Pages.Count)
            {
                sSection = (sSection + way + sSections.Count) % sSections.Count;
                Section s = sSections[sSection];
                if (!s.Built) Fill(s);
                sPage = way < 0 ? s.Pages.Count - 1 : 0;
            }
            Reveal();
        }

        private static void Reveal()
        {
            for (int i = 0; i < sSections.Count; i++)
                for (int k = 0; k < sSections[i].Pages.Count; k++)
                    foreach (Text t in sSections[i].Pages[k]) t.Visible = i == sSection && k == sPage;
            Section s = sSections[sSection];
            Rect box = TasteBoard.Fit(sTitle, s.Pages.Count > 1 ? s.Title + " (" + (sPage + 1) + "/" + s.Pages.Count + ")" : s.Title, kWidth);
            sTitle.Area = UiScale.Box((float)Math.Round((kFrameWidth - box.Width) / 2f), (float)Math.Round(23f - box.Height / 2f), box.Width + 1f, box.Height);
            if (sWhere == null) return;
            box = TasteBoard.Fit(sWhere, sSection == 0 ? EmotionText.Get("OptMore") : (sSection + 1) + " / " + sSections.Count, 380f);
            sWhere.Area = UiScale.Box(kLeft + 70f, (float)Math.Round(kFrameHeight - 26f - box.Height / 2f), box.Width + 1f, box.Height);
        }

        // Un mod dont les reglages ne s'affichent pas n'empeche pas les autres.
        private static void Fill(Section s)
        {
            s.Built = true;
            s.Pages.Add(new List<Text>());
            float y = kFirst - 14f;
            foreach (CustomSetting c in CustomSettings.OfMod(s.Mod))
            {
                int marks = s.Marks.Count;
                sPart = new List<Text>();
                try
                {
                    float height = Row(s, c, y);
                    List<Text> page = s.Pages[s.Pages.Count - 1];
                    if (y + height > kLast && page.Count > 0)
                    {
                        foreach (Text t in sPart) t.Position = new Vector2(t.Position.x, t.Position.y + UiScale.Px(kFirst - 14f - y));
                        y = kFirst - 14f;
                        page = new List<Text>();
                        s.Pages.Add(page);
                    }
                    page.AddRange(sPart);
                    y += height;
                }
                catch (Exception ex)
                {
                    Main.Error(ex);
                    foreach (Text t in sPart) if (t != null) t.Visible = false;
                    s.Marks.RemoveRange(marks, s.Marks.Count - marks);
                }
                finally { sPart = null; }
            }
        }

        private static string Pending(CustomSetting c)
        {
            string value;
            return sChoices.TryGetValue(c, out value) ? value : CustomSettings.ValueOf(c);
        }

        // Un reglage, pose a partir de y. Renvoie la hauteur prise.
        private static float Row(Section s, CustomSetting c, float y)
        {
            float top = y, left = 0f;
            if (c.Type == SettingType.Check)
            {
                left = kLabelX;
                Mark m = Tick("emotionsts3_opt_check", 0f, y + 13f);
                Text name = Label("", 0f, 0f, kWidth);
                y += Math.Max(26f, Under(name, c.Name, left, y + 6f) + 8f);
                Listen(m.Box, delegate { Flip(c); });
                Listen(name, delegate { Flip(c); });
                s.Marks.Add(delegate { Set(m, Pending(c) == "true"); });
            }
            else if (c.Type == SettingType.Number)
            {
                y += Math.Max(28f, Under(Label("", 0f, 0f, kWidth), c.Name, 0f, y + 6f, kWidth - 150f) + 8f);
                Text value = Label("", 0f, 0f, kWidth);
                float right = kLeft + kWidth;
                Text minus = Button("emotionsts3_opt_minus", right - 130f, top, 26f, null, delegate { sChoices[c] = c.Move(Pending(c), -1); });
                Button("emotionsts3_opt_plus", right - 26f, top, 26f, null, delegate { sChoices[c] = c.Move(Pending(c), 1); });
                s.Marks.Add(delegate
                {
                    Rect box = TasteBoard.Fit(value, Pending(c), 74f);
                    // Le bouton dit ou est la ligne : elle a pu passer a la page suivante.
                    value.Area = UiScale.Box((float)Math.Round(right - 65f - box.Width / 2f), (float)Math.Round(minus.Position.y / UiScale.Now + 13f - box.Height / 2f), box.Width + 1f, box.Height);
                });
            }
            else
            {
                y += Under(Label("", 0f, 0f, kWidth), c.Name, 0f, y + 6f) + 12f;
                int longest = 0;
                foreach (string name in c.ChoiceNames) longest = Math.Max(longest, name.Length);
                int columns = Math.Min(c.Choices.Length, longest <= 12 ? 4 : longest <= 18 ? 3 : 2);
                float wide = (float)Math.Floor(kWidth / columns), line = 0f;
                for (int i = 0; i < c.Choices.Length; i++)
                {
                    string choice = c.Choices[i];
                    if (i > 0 && i % columns == 0) { y += line; line = 0f; }
                    float x = i % columns * wide;
                    Mark m = Tick("emotionsts3_opt_radio", x, y + 13f);
                    Text name = Label("", 0f, 0f, kWidth);
                    line = Math.Max(line, Math.Max(28f, Under(name, c.ChoiceNames[i], x + kLabelX, y + 6f, wide - kLabelX - 4f) + 10f));
                    Clicked pick = delegate { sChoices[c] = choice; };
                    Listen(m.Box, pick);
                    Listen(name, pick);
                    s.Marks.Add(delegate { Set(m, Pending(c) == choice); });
                }
                y += line;
            }
            if (c.Info != null) y += Under(Label("", 0f, 0f, kWidth), c.Info, left, y) + 2f;
            return y - top + 14f;
        }

        private static void Flip(CustomSetting c) { sChoices[c] = Pending(c) == "true" ? "false" : "true"; }

        private static Text Button(string png, float x, float y, float size, string tip, Clicked action)
        {
            Text t = New();
            EmotionHud.SetBackground(t, png);
            t.Area = UiScale.Box(x, y, size, size);
            if (tip != null) t.TooltipText = EmotionText.Get(tip);
            Listen(t, action);
            return t;
        }

        private static Text Label(string caption, float x, float middle, float width)
        {
            Text t = TasteBoard.Style(New(), false);
            t.TextColor = new Color(0xFF0B236D); // celle des options du jeu
            Rect box = TasteBoard.Fit(t, caption, width);
            t.Area = UiScale.Box(kLeft + x, (float)Math.Round(middle - box.Height / 2f), box.Width + 1f, box.Height);
            return t;
        }

        // Texte sur plusieurs lignes, pose sous top.
        private static void Under(Text t, string caption, float top) { Under(t, caption, 0f, top, kWidth); }

        private static float Under(Text t, string caption, float x, float top) { return Under(t, caption, x, top, kWidth - x); }

        private static float Under(Text t, string caption, float x, float top, float width)
        {
            Rect box = TasteBoard.Fit(t, caption, width);
            t.Area = UiScale.Box(kLeft + x, (float)Math.Round(top), box.Width + 1f, box.Height);
            return box.Height;
        }

        private static void Heading(string key, float middle)
        {
            Label(EmotionText.Get(key), 0f, middle, kWidth);
            Text line = New();
            EmotionHud.SetBackground(line, "emotionsts3_opt_line");
            line.Area = UiScale.Box(kLeft, middle + 11f, kWidth, 3f);
        }

        // Chaque element passe par ici, pour etre range dans sa page.
        private static Text New()
        {
            Text t = EmotionHud.CreateShown(sRoot);
            if (t == null) throw new InvalidOperationException("Options window: no window");
            t.Caption = "";
            if (sPart != null) sPart.Add(t);
            return t;
        }

        private static Mark Tick(string png, float x, float middle)
        {
            Mark m = new Mark();
            m.Off = png;
            m.On = png + "_on";
            m.Box = New();
            EmotionHud.SetBackground(m.Box, m.Off);
            m.Box.Area = UiScale.Box(kLeft + x, middle - 13f, 26f, 26f);
            return m;
        }

        // La case et son nom repondent tous deux au clic.
        private static Mark Choice(string png, string caption, float x, float middle, float width, Clicked action)
        {
            Mark m = Tick(png, x, middle);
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
            foreach (Section s in sSections) foreach (Clicked mark in s.Marks) mark();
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
            Dictionary<CustomSetting, string> choices = sChoices;
            Close();
            // Les questions s'ouvrent dans leur propre tache, jamais dans un clic.
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { if (GameStates.IsLiveState) { Apply(pace, book, hard, toggle); if (!Store.sDisabled) CustomSettings.Apply(choices); } }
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
