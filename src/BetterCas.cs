using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // Better CAS a sa propre ligne « Attirance » (hommes, femmes, les deux). Quand il est la, l'orientation se choisit
    // a cet endroit seulement : ses trois boutons, puis deux lignes
    // de boutons identiques, ecrits en toutes lettres. Ce qui est dessous descend d'autant.
    // Tout passe par reflexion : aucune dependance a la compilation.
    public static class BetterCas
    {
        private const uint kLabel = 0x0bca5120, kMenButton = 0x0bca5121; // Femmes : +1 ; les deux : +2
        private const uint kOurLabel = 0x6e5a0000, kOurButton = 0x6e5a0010; // autres numeros : Better CAS ne les confond pas
        private const ulong kRowLayout = 0xcaec0fef346ba835; // la ligne « Attirance » du package de Better CAS
        private const float kExtra = 112f; // hauteur ajoutee, pour des boutons de 42

        private static bool sSearched, sFailed;
        private static MethodInfo sGet, sSet;

        private static WindowBase sHost;
        private static readonly WindowBase[] sRows = new WindowBase[2];
        private static readonly Button[] sButtons = new Button[5];
        private static readonly int[] sValues = new int[] { (int)Attracted.Nobody, (int)Attracted.Auto, 10 + (int)LoveStyle.Full, 10 + (int)LoveStyle.Asexual, 10 + (int)LoveStyle.Aromantic };
        // Ce que nous avons deplace : si Better CAS refait sa mise en page, on recommence.
        private static readonly Dictionary<WindowBase, float> sMoved = new Dictionary<WindowBase, float>();
        private static float sHeight, sDelta;
        // Fonds et cadres etires : leur hauteur d'origine.
        private static readonly Dictionary<WindowBase, float> sStretched = new Dictionary<WindowBase, float>();
        private static bool sDumped;

        public static bool Present
        {
            get
            {
                if (!sSearched)
                {
                    sSearched = true;
                    try
                    {
                        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            Type t = a.GetType("BetterCAS.BetterCASIdentity");
                            if (t == null) continue;
                            sGet = t.GetMethod("GetChoice");
                            sSet = t.GetMethod("SetChoice");
                            break;
                        }
                    }
                    catch (Exception ex) { Fail(ex); } // sans detection, Emotions se comporte comme sans Better CAS
                }
                return sGet != null && sSet != null && !sFailed;
            }
        }

        // 0 : aucun choix ; 1 a 3 : les memes valeurs que Attracted.
        private static int Get(SimDescription d) { return (byte)sGet.Invoke(null, new object[] { d }); }
        private static void Set(SimDescription d, int choice) { sSet.Invoke(null, new object[] { d, (byte)choice }); }

        // Apres un choix fait par Emotions : Better CAS doit avoir le meme, sinon il reecrit l'ancien.
        public static void Push(SimDescription d, Attracted a)
        {
            if (!Present) return;
            try
            {
                Set(d, a == Attracted.Nobody ? 0 : (int)a);
                // Retour au jeu : des compteurs a +-50 seraient relus comme un choix.
                if (a == Attracted.Auto && Get(d) != 0) d.mGenderPreferenceMale = d.mGenderPreferenceFemale = 0;
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Reprend un choix fait dans Better CAS ; une ancienne sauvegarde d'Emotions lui est transmise.
        public static void Sync(SimDescription d)
        {
            if (!Present || d == null || Store.sDisabled) return;
            try
            {
                SimState s = Tastes.StateOf(d);
                int theirs = Get(d);
                if (theirs == 0)
                {
                    if (s != null && s.Attracted != 0 && s.Attracted != (int)Attracted.Nobody) Set(d, s.Attracted);
                    return;
                }
                if (s == null) s = Store.Get(d.SimDescriptionId);
                if (s.Attracted == theirs) return;
                if (s.Attracted == 0) s.OldMale = s.OldFemale = 0;
                s.Attracted = theirs;
                Intimacy.Reset();
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Appele a chaque image par GameMenus.
        public static void Refresh()
        {
            if (!Present) return;
            try
            {
                if (CASPuck.Instance == null) { Reset(); return; }
                Button men = UIManager.GetMainWindow().GetChildByID(kMenButton, true) as Button;
                if (men == null) { Reset(); return; }
                WindowBase label = men.Parent, panel = label.Parent;
                if ((object)label != (object)sHost) Create(label, panel);

                SimDescription d = CasTastes.Current();
                bool shown = d != null && label.Visible;
                foreach (WindowBase row in sRows) row.Visible = shown;
                Arrange(panel, label, men, shown);
                if (!shown) return;

                Sync(d);
                SimState s = Tastes.StateOf(d);
                int attracted = (int)Orientation.Of(s), love = (int)Orientation.StyleOf(s);

                // Sans choix, Better CAS allume « Les deux » : corriger.
                for (uint i = 0; i < 3; i++)
                {
                    Button b = label.GetChildByID(kMenButton + i, false) as Button;
                    if (b != null) Light(b, attracted == i + 1);
                }
                for (int i = 0; i < sButtons.Length; i++)
                {
                    bool style = sValues[i] >= 10;
                    sButtons[i].Enabled = !style || attracted != (int)Attracted.Nobody;
                    Light(sButtons[i], style ? attracted != (int)Attracted.Nobody && love == sValues[i] - 10 : attracted == sValues[i]);
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Light(Button b, bool on) { if (b.Selected != on) b.Selected = on; }

        // Deux copies de la ligne de Better CAS : meme apparence que ses boutons.
        private static void Create(WindowBase label, WindowBase panel)
        {
            Reset();
            string[] texts = new string[] { "Attracted4", "Attracted0", "Love0", "Love1", "Love2" };
            string[] tips = new string[] { "AttractedTip4", "AttractedTip0", "LoveTip0", "LoveTip1", "LoveTip2" };
            for (int row = 0; row < 2; row++)
            {
                if (UIManager.LoadLayoutAndAddToWindow(new ResourceKey(kRowLayout, 0x025c95b6u, 0u), panel) == null)
                    throw new InvalidOperationException("Better CAS: row layout not found");
                WindowBase copy = null;
                for (uint i = 0; i < 300 && copy == null; i++)
                {
                    WindowBase child = panel.GetChildByIndex(i);
                    if (child == null) break;
                    if (child.ID == kLabel && (object)child != (object)label) copy = child;
                }
                if (copy == null) throw new InvalidOperationException("Better CAS: row not found");
                copy.ID = kOurLabel + (uint)row;
                sRows[row] = copy;
                ((Text)copy).Caption = row == 0 ? "" : EmotionText.Get("PickLove");
                WindowBase line = copy.GetChildByIndex(0);
                if (row == 0 && line != null && !(line is Button)) line.Visible = false;

                int count = row == 0 ? 2 : 3, first = row == 0 ? 0 : 2;
                for (uint i = 0; i < 3; i++)
                {
                    Button b = copy.GetChildByID(kMenButton + i, false) as Button;
                    if (b == null) throw new InvalidOperationException("Better CAS: button not found");
                    b.ID = kOurButton + (uint)(row * 3) + i;
                    if (i >= count) { b.Visible = false; continue; }
                    int at = first + (int)i;
                    b.Caption = EmotionText.Get(texts[at]);
                    b.TooltipText = EmotionText.Get(tips[at]);
                    int value = sValues[at];
                    b.Click += delegate(WindowBase sender, UIButtonClickEventArgs args) { args.Handled = true; Click(value); };
                    sButtons[at] = b;
                }
            }
            // Premiere ligne : deux boutons se partagent toute la largeur.
            Rect a = sButtons[0].Area, z = sButtons[1].Area;
            float left = a.TopLeft.x, width = (z.BottomRight.x + z.Width - left) / 2f;
            sButtons[0].Area = EmotionHud.Box(left, a.TopLeft.y, width, a.Height);
            sButtons[1].Area = EmotionHud.Box(left + width, a.TopLeft.y, width, a.Height);
            sHost = label;
        }

        // Place les deux lignes, descend ce qui suit et agrandit le panneau ; annule quand elles sont cachees.
        private static void Arrange(WindowBase panel, WindowBase label, Button men, bool shown)
        {
            float scale = men.Area.Height / 42f;
            Rect own = label.Area;
            for (int row = 0; row < 2; row++)
            {
                float y = own.TopLeft.y + (row == 0 ? 46f : 112f) * scale;
                if (Math.Abs(sRows[row].Area.TopLeft.y - y) > 0.5f) sRows[row].Area = EmotionHud.Box(own.TopLeft.x, y, own.Width, own.Height);
            }

            float delta = shown ? kExtra * scale : 0f;
            float limit = own.TopLeft.y + men.Area.BottomRight.y - 4f;
            List<WindowBase> move = new List<WindowBase>();
            List<float> to = new List<float>();
            for (uint i = 0; i < 300; i++)
            {
                WindowBase w = panel.GetChildByIndex(i);
                if (w == null) break;
                if ((object)w == (object)label || (object)w == (object)sRows[0] || (object)w == (object)sRows[1]) continue;
                float y = w.Area.TopLeft.y, mine;
                bool ours = sMoved.TryGetValue(w, out mine) && Math.Abs(y - mine) < 0.5f;
                float original = ours ? y - sDelta : y;
                if (!ours && (!shown || original < limit)) continue;
                move.Add(w);
                to.Add(original + delta);
            }

            // La hauteur d'abord : des fenetres ancrees en bas bougent avec elle, puis sont replacees.
            Rect box = panel.Area;
            float height = Math.Abs(box.Height - sHeight) < 0.5f ? box.Height - sDelta + delta : box.Height + delta;
            if (Math.Abs(box.Height - height) > 0.5f) panel.Area = EmotionHud.Box(box.TopLeft.x, box.TopLeft.y, box.Width, height);
            sHeight = height;
            sDelta = delta;

            sMoved.Clear();
            for (int i = 0; i < move.Count; i++)
            {
                Rect r = move[i].Area;
                if (Math.Abs(r.TopLeft.y - to[i]) > 0.5f) move[i].Area = EmotionHud.Box(r.TopLeft.x, to[i], r.Width, r.Height);
                if (shown) sMoved[move[i]] = to[i];
            }

            // Le fond n'est pas la fenetre du panneau : etirer tout cadre de sa largeur qui traverse la nouvelle zone.
            Stretch(panel.Parent ?? panel, panel, Top(panel) + limit, delta, scale, 0);
            if (!shown) sStretched.Clear();
            else if (!sDumped) Dump(panel);
        }

        private static float Top(WindowBase w) { return w.WindowToScreen(new Vector2(0f, 0f)).y; }

        private static void Stretch(WindowBase w, WindowBase panel, float line, float delta, float scale, int depth)
        {
            if (w != panel && w != sRows[0] && w != sRows[1])
            {
                Rect r = w.Area;
                float original;
                if (!sStretched.TryGetValue(w, out original))
                {
                    float top = Top(w), ratio = r.Width / panel.Area.Width;
                    bool frame = delta > 0f && w.Visible && ratio > 0.7f && ratio < 1.5f && r.Height > 300f * scale && top < line && top + r.Height > line;
                    original = frame ? r.Height : 0f;
                    if (frame) sStretched[w] = original;
                }
                if (original > 0f && Math.Abs(r.Height - original - delta) > 0.5f)
                    w.Area = EmotionHud.Box(r.TopLeft.x, r.TopLeft.y, r.Width, original + delta);
            }
            if (depth >= 3) return;
            for (uint i = 0; i < 300; i++)
            {
                WindowBase child = w.GetChildByIndex(i);
                if (child == null) break;
                Stretch(child, panel, line, delta, scale, depth + 1);
            }
        }

        // Une fois par session : la disposition des fenetres, dans un ScriptError_*.xml, pour corriger si le fond reste court.
        private static void Dump(WindowBase panel)
        {
            sDumped = true;
            StringBuilder text = new StringBuilder();
            Describe(text, panel.Parent ?? panel, panel, 0);
            Log.Write("Better CAS layout report (not an error)", text.ToString());
        }

        private static void Describe(StringBuilder text, WindowBase w, WindowBase panel, int depth)
        {
            Rect r = w.Area;
            text.Append('\n').Append(' ', depth).Append(w.GetType().Name).Append(' ').Append(w.ID.ToString("x"))
                .Append(' ').Append((int)r.TopLeft.x).Append(',').Append((int)r.TopLeft.y).Append(' ').Append((int)r.Width).Append('x').Append((int)r.Height)
                .Append(w.Visible ? "" : " hidden").Append(w == panel ? " PANEL" : "");
            if (depth >= 3) return;
            for (uint i = 0; i < 300 && text.Length < 20000; i++)
            {
                WindowBase child = w.GetChildByIndex(i);
                if (child == null) break;
                Describe(text, child, panel, depth + 1);
            }
        }

        private static void Click(int value)
        {
            try
            {
                SimDescription d = CasTastes.Current();
                if (d == null) return;
                TasteBoard.Choose(d, TasteRules.Slots, value);
                Intimacy.Reset();
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Le jeu detruit ces fenetres avec les siennes.
        public static void Reset()
        {
            sHost = null;
            sMoved.Clear();
            sStretched.Clear();
            sHeight = sDelta = 0f;
        }

        // En cas d'erreur, Emotions reprend sa propre interface pour la session.
        private static void Fail(Exception ex)
        {
            sFailed = true;
            Main.Error(ex);
        }
    }
}
