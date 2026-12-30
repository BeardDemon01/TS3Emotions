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
    // Choix des attirances et de l'orientation, avec les listes du jeu. S'ouvre en jeu (plaque) et dans le CAS.
    public static class TasteWindow
    {
        private static bool sOpen;

        public static void Open(SimDescription d) { Start(d, delegate { Run(d, false); }); }

        // Un seul reglage : 0 et 1 = ce qui plait, 2 = ce qui refroidit, 3 = orientation.
        public static void OpenSlot(SimDescription d, int slot)
        {
            Start(d, delegate { if (slot == 3) Run(d, true); else PickSlot(d, slot); });
        }

        private static void Start(SimDescription d, Sims3.UI.Function action)
        {
            if (sOpen || d == null) return;
            sOpen = true;
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { action(); }
                catch (Exception ex) { Main.Error(ex); }
                finally { sOpen = false; }
            }));
        }

        // Un choix ramene a la liste ; la fermer termine.
        private static void Run(SimDescription d, bool orientationOnly)
        {
            while (true)
            {
                SimState s = Tastes.StateOf(d);
                if (s == null) s = Store.Get(d.SimDescriptionId);
                List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>();
                if (!orientationOnly)
                {
                    rows.Add(Row(0, EmotionText.Get("PickLikes"), Tastes.LikesText(d)));
                    rows.Add(Row(1, EmotionText.Get("PickOff"), Tastes.OffText(d)));
                }
                rows.Add(Row(2, EmotionText.Get("PickAttracted"), EmotionText.Get("Attracted" + s.Attracted)));
                rows.Add(Row(3, EmotionText.Get("PickLove"), EmotionText.Get("Love" + s.LoveStyle)));
                if (s.TastesSet && !orientationOnly) rows.Add(Row(4, EmotionText.Get("PickRandom"), ""));
                if (d.CreatedSim != null && !orientationOnly) rows.Add(Row(5, EmotionText.Get("PickLook"), Tastes.LookText(d.CreatedSim)));
                List<object> picked = Ask(EmotionText.Get("PickTitle", d.FirstName), rows, 1, null, "PickSetting", "PickNow");
                if (picked == null) break;
                switch ((int)picked[0])
                {
                    case 0: PickTastes(d, true); break;
                    case 1: PickTastes(d, false); break;
                    case 2: PickAttracted(d, s); break;
                    case 3: PickLove(d, s); break;
                    case 4: Tastes.Forget(d); break;
                }
            }
            Finish(d);
        }

        private static void Finish(SimDescription d)
        {
            Intimacy.Reset();
            if (d.CreatedSim != null && !Store.sDisabled) EmotionEngine.Update(d.CreatedSim);
        }

        private static void PickTastes(SimDescription d, bool likes)
        {
            int one, two, off;
            Tastes.Of(d, out one, out two, out off);
            List<object> picked = AskTastes(EmotionText.Get(likes ? "AskLikes" : "AskOff", d.FirstName), likes ? 2 : 1, likes ? one : off, likes ? two : -1, -1);
            if (picked == null) return;
            picked.RemoveAll(delegate(object o) { return (int)o < 0; });
            int a = picked.Count > 0 ? (int)picked[0] : -1, b = picked.Count > 1 ? (int)picked[1] : -1;
            if (likes) Tastes.Set(d, a, b, off, true); else Tastes.Set(d, one, two, a, false);
        }

        private static void PickSlot(SimDescription d, int slot)
        {
            int one, two, off;
            Tastes.Of(d, out one, out two, out off);
            // L'autre attirance n'est pas proposee : un critere ne compte qu'une fois.
            List<object> picked = AskTastes(EmotionText.Get(slot == 2 ? "AskOff" : "AskLike", d.FirstName), 1,
                slot == 0 ? one : slot == 1 ? two : off, -1, slot == 0 ? two : slot == 1 ? one : -1);
            if (picked == null) return;
            int taste = (int)picked[0];
            if (slot == 0) Tastes.Set(d, taste, two, off, true);
            else if (slot == 1) Tastes.Set(d, one, taste, off, true);
            else Tastes.Set(d, one, two, taste, false);
            Finish(d);
        }

        // hidden : critere a ne pas proposer, -1 s'il n'y en a pas.
        private static List<object> AskTastes(string title, int count, int now, int alsoNow, int hidden)
        {
            List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>(), before = new List<ObjectPicker.RowInfo>();
            rows.Add(Row(-1, Tastes.Name(-1), ""));
            foreach (bool look in new bool[] { true, false })
                for (int i = 0; i < TasteRules.Count; i++)
                {
                    if (TasteRules.IsLook(i) != look || i == hidden) continue;
                    ObjectPicker.RowInfo row = Row(i, Tastes.Name(i), EmotionText.Get(look ? "GroupLook" : "GroupInside"));
                    rows.Add(row);
                    if (i == now || i == alsoNow) before.Add(row);
                }
            if (before.Count == 0) before.Add(rows[0]);
            return Ask(title, rows, count, before, "PickTaste", "PickGroup");
        }

        private static void PickAttracted(SimDescription d, SimState s)
        {
            object picked = PickOne("PickAttracted", "Attracted", 5, s.Attracted);
            if (picked != null) Orientation.Choose(d, s, (Attracted)(int)picked);
        }

        private static void PickLove(SimDescription d, SimState s)
        {
            object picked = PickOne("PickLove", "Love", 3, s.LoveStyle);
            if (picked != null) s.LoveStyle = (int)picked;
        }

        private static object PickOne(string title, string key, int count, int now)
        {
            List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>(), before = new List<ObjectPicker.RowInfo>();
            for (int i = 0; i < count; i++) rows.Add(Row(i, EmotionText.Get(key + i), EmotionText.Get(key + "Tip" + i)));
            if (now >= 0 && now < count) before.Add(rows[now]);
            List<object> picked = Ask(EmotionText.Get(title), rows, 1, before, "PickSetting", "PickEffect");
            return picked == null ? null : picked[0];
        }

        private static ObjectPicker.RowInfo Row(int item, string name, string detail)
        {
            List<ObjectPicker.ColumnInfo> columns = new List<ObjectPicker.ColumnInfo>();
            columns.Add(new ObjectPicker.TextColumn(name));
            columns.Add(new ObjectPicker.TextColumn(detail));
            return new ObjectPicker.RowInfo(item, columns);
        }

        // Null : fenetre fermee sans rien choisir.
        private static List<object> Ask(string title, List<ObjectPicker.RowInfo> rows, int count, List<ObjectPicker.RowInfo> before, string left, string right)
        {
            List<ObjectPicker.HeaderInfo> headers = new List<ObjectPicker.HeaderInfo>();
            headers.Add(new ObjectPicker.HeaderInfo(EmotionText.Prefix + left, EmotionText.Prefix + left, 260));
            headers.Add(new ObjectPicker.HeaderInfo(EmotionText.Prefix + right, EmotionText.Prefix + right, 330));
            List<ObjectPicker.TabInfo> tabs = new List<ObjectPicker.TabInfo>();
            tabs.Add(new ObjectPicker.TabInfo("shop_all_r2", title, rows));
            List<ObjectPicker.RowInfo> result = ObjectPickerDialog.Show(true, CASPuck.Instance == null ? ModalDialog.PauseMode.PauseSimulator : ModalDialog.PauseMode.PauseTask, title,
                EmotionText.Get("PickOk"), EmotionText.Get("PickClose"), tabs, headers, count, new Vector2(-1f, -1f), false, before);
            if (result == null) return null;
            List<object> items = new List<object>();
            foreach (ObjectPicker.RowInfo row in result) if (row != null) items.Add(row.Item);
            return items.Count == 0 ? null : items;
        }
    }

    // Dans le CAS : une section du panneau Personnalite, sous la voix, et la meme entree dans le menu "...".
    // Aucun fichier de l'interface n'est remplace, donc pas de conflit avec les mods qui changent cet ecran.
    // Une erreur ici retire la section pour la session : le CAS doit toujours continuer.
    public static class CasTastes
    {
        private const float kSlot = 44f, kIcon = 32f, kBadge = 16f, kGap = 8f; // tailles des images, voir tools/make_taste_icons.py

        private static CASCharacter sPanel;
        private static readonly List<Text> sAll = new List<Text>();
        private static readonly Text[] sSlots = new Text[4], sIcons = new Text[4];
        private static Rect sArea; // toute la section, dans le panneau
        private static string sShown = "";
        private static bool sFailed;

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
                if (sAll.Count == 0) return;
                SimDescription d = Current();
                bool show = d != null && !Covers(panel, panel.mBioWindow) && !Covers(panel, panel.mWindowFavoriteFood)
                    && !Covers(panel, panel.mWindowFavoriteMusic) && !Covers(panel, panel.mWindowFavoriteColor);
                if (show) Fill(d);
                foreach (Text t in sAll) if (t.Visible != show) t.Visible = show;
            }
            catch (Exception ex)
            {
                sFailed = true;
                try { foreach (Text t in sAll) t.Visible = false; } catch (Exception) { }
                Forget();
                Main.Error(ex); // le menu "..." reste disponible
            }
        }

        // Le jeu detruit nos fenetres avec les siennes.
        private static void Forget()
        {
            sPanel = null;
            sShown = "";
            sAll.Clear();
            for (int i = 0; i < 4; i++) sSlots[i] = sIcons[i] = null;
        }

        public static void Reset() { Forget(); sFailed = false; }

        // Place d'une fenetre dans le panneau, quel que soit son parent direct.
        private static Rect Place(WindowBase w, WindowBase panel)
        {
            float x = 0f, y = 0f;
            Rect own = w.Area;
            WindowBase p = w.Parent;
            for (int i = 0; i < 20 && p != null && p != panel; i++) { x += p.Area.TopLeft.x; y += p.Area.TopLeft.y; p = p.Parent; }
            return EmotionHud.Box(own.TopLeft.x + x, own.TopLeft.y + y, own.Width, own.Height);
        }

        public static bool Overlap(Rect a, Rect b)
        {
            return a.TopLeft.x < b.BottomRight.x && b.TopLeft.x < a.BottomRight.x && a.TopLeft.y < b.BottomRight.y && b.TopLeft.y < a.BottomRight.y;
        }

        // Biographie ou liste des favoris ouverte par-dessus : lui laisser la place.
        private static bool Covers(CASCharacter panel, Window w) { return w != null && w.Visible && Overlap(Place(w, panel), sArea); }

        // Le titre "Voix" : meme style et meme marge pour le notre.
        private static Text Heading(WindowBase parent, CASCharacter panel, float top, float bottom, int depth)
        {
            for (uint i = 0; i < 60; i++)
            {
                WindowBase child = parent.GetChildByIndex(i);
                if (child == null) break;
                Text text = child as Text;
                if (text != null && text.Visible && !string.IsNullOrEmpty(text.Caption))
                {
                    Rect r = Place(text, panel);
                    if (r.TopLeft.y >= top && r.BottomRight.y <= bottom) return text;
                }
                if (depth > 0 && child.Visible && (text = Heading(child, panel, top, bottom, depth - 1)) != null) return text;
            }
            return null;
        }

        private static Text Add(WindowBase parent, string png, float x, float y, float width, float height)
        {
            Text t = EmotionHud.Create(parent);
            if (t == null) throw new InvalidOperationException("CAS section: no window");
            sAll.Add(t);
            EmotionHud.SetBackground(t, png);
            t.Caption = "";
            t.Area = EmotionHud.Box((float)Math.Round(x), (float)Math.Round(y), width, height);
            return t;
        }

        private static void Create(CASCharacter panel)
        {
            Forget();
            Window voices = panel.mVoicesWindow;
            if (voices == null || panel.mPitchSlider == null || panel.voiceButtonA == null || panel.mButtonFavoriteColor == null) return; // panneau pas encore pret
            sPanel = panel;
            if (!Main.kCasButton) return;

            Rect slider = Place(panel.mPitchSlider, panel), voice = Place(panel.voiceButtonA, panel), color = Place(panel.mButtonFavoriteColor, panel), all = Place(voices, panel);
            Text model = Heading(voices, panel, color.BottomRight.y - 6f, voice.TopLeft.y + 6f, 3);
            float left = (model == null ? slider.TopLeft.x - 48f : Place(model, panel).TopLeft.x) + Main.kCasButtonOffsetX;
            float top = slider.BottomRight.y + 2f;
            // Il manque un peu de place : remonter de quelques pixels, sans toucher au curseur.
            float extra = top + 72f - (all.BottomRight.y - 12f);
            top += Main.kCasButtonOffsetY - Math.Max(0f, Math.Min(extra, 8f));
            left -= all.TopLeft.x;
            top -= all.TopLeft.y;

            Text title = Add(voices, "emotionsts3_empty", left, top, 200f, 18f);
            title.TextColor = model == null ? new Color(0xFF3A3C9A) : model.TextColor;
            if (model != null) title.TextStyle = model.TextStyle;
            title.Caption = EmotionText.Get("CasButton");
            title.AutoSize(false);
            title.AutoSize(true);
            float line = (float)Math.Round(top) + Math.Min(title.Area.Height, 20f);
            Add(voices, "emotionsts3_line", left, line, 268f, 3f);

            float y = line + 7f;
            for (int i = 0; i < 4; i++)
            {
                float x = left + 4f + i * (kSlot + kGap) + (i == 3 ? kGap : 0f); // l'orientation est un peu a part
                int slot = i;
                sSlots[i] = Add(voices, "emotionsts3_slot", x, y, kSlot, kSlot);
                sIcons[i] = Add(voices, "emotionsts3_empty", x + (kSlot - kIcon) / 2f, y + (kSlot - kIcon) / 2f, kIcon, kIcon);
                if (i < 3) Add(voices, i == 2 ? "emotionsts3_badge_off" : "emotionsts3_badge_like", x + kSlot - kBadge + 3f, y + kSlot - kBadge + 3f, kBadge, kBadge);
                sSlots[i].IgnoreMouse = false; // l'icone et le coeur, poses dessus, laissent passer la souris
                sSlots[i].MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { OnClick(slot, args); };
            }
            sArea = EmotionHud.Box(left + all.TopLeft.x, top + all.TopLeft.y, 268f, y + kSlot + 3f - top);
        }

        private static void Fill(SimDescription d)
        {
            int one, two, off;
            Tastes.Of(d, out one, out two, out off);
            SimState s = Tastes.StateOf(d);
            int attracted = (int)Orientation.Of(s);
            string key = d.SimDescriptionId + "|" + one + "|" + two + "|" + off + "|" + attracted + "|" + (int)Orientation.StyleOf(s);
            if (key == sShown) return;
            sShown = key;
            Show(0, TasteIcon(one), EmotionText.Get("CasLike", Tastes.Name(one)));
            Show(1, TasteIcon(two), EmotionText.Get("CasLike", Tastes.Name(two)));
            Show(2, TasteIcon(off), EmotionText.Get("CasOff", Tastes.Name(off)));
            Show(3, "emotionsts3_orient_" + attracted, EmotionText.Get("OrientationNow", Orientation.Describe(s)));
        }

        public static string TasteIcon(int taste) { return "emotionsts3_taste_" + (taste < 0 ? "none" : taste.ToString()); }

        private static void Show(int slot, string png, string tip)
        {
            EmotionHud.SetBackground(sIcons[slot], png);
            sSlots[slot].TooltipText = tip;
        }

        private static void OnClick(int slot, UIMouseEventArgs args)
        {
            try
            {
                if (args.MouseKey != MouseKeys.kMouseLeft) return;
                args.Handled = true;
                TasteWindow.OpenSlot(Current(), slot);
            }
            catch (Exception ex) { Main.Error(ex); }
        }
    }
}
