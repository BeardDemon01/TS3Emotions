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

        public static void Open(SimDescription d)
        {
            if (sOpen || d == null) return;
            sOpen = true;
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { Run(d); }
                catch (Exception ex) { Main.Error(ex); }
                finally { sOpen = false; }
            }));
        }

        // Un choix ramene a la liste ; la fermer termine.
        private static void Run(SimDescription d)
        {
            while (true)
            {
                SimState s = Tastes.StateOf(d);
                if (s == null) s = Store.Get(d.SimDescriptionId);
                List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>();
                rows.Add(Row(0, EmotionText.Get("PickLikes"), Tastes.LikesText(d)));
                rows.Add(Row(1, EmotionText.Get("PickOff"), Tastes.OffText(d)));
                rows.Add(Row(2, EmotionText.Get("PickAttracted"), EmotionText.Get("Attracted" + s.Attracted)));
                rows.Add(Row(3, EmotionText.Get("PickLove"), EmotionText.Get("Love" + s.LoveStyle)));
                if (s.TastesSet) rows.Add(Row(4, EmotionText.Get("PickRandom"), ""));
                if (d.CreatedSim != null) rows.Add(Row(5, EmotionText.Get("PickLook"), Tastes.LookText(d.CreatedSim)));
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
            Intimacy.Reset();
            if (d.CreatedSim != null && !Store.sDisabled) EmotionEngine.Update(d.CreatedSim);
        }

        private static void PickTastes(SimDescription d, bool likes)
        {
            int one, two, off;
            Tastes.Of(d, out one, out two, out off);
            List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>(), before = new List<ObjectPicker.RowInfo>();
            rows.Add(Row(-1, Tastes.Name(-1), ""));
            foreach (bool look in new bool[] { true, false })
                for (int i = 0; i < TasteRules.Count; i++)
                {
                    if (TasteRules.IsLook(i) != look) continue;
                    ObjectPicker.RowInfo row = Row(i, Tastes.Name(i), EmotionText.Get(look ? "GroupLook" : "GroupInside"));
                    rows.Add(row);
                    if (likes ? i == one || i == two : i == off) before.Add(row);
                }
            if (before.Count == 0) before.Add(rows[0]);
            List<object> picked = Ask(EmotionText.Get(likes ? "AskLikes" : "AskOff", d.FirstName), rows, likes ? 2 : 1, before, "PickTaste", "PickGroup");
            if (picked == null) return;
            picked.RemoveAll(delegate(object o) { return (int)o < 0; });
            int a = picked.Count > 0 ? (int)picked[0] : -1, b = picked.Count > 1 ? (int)picked[1] : -1;
            if (likes) Tastes.Set(d, a, b, off, true); else Tastes.Set(d, one, two, a, false);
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
            List<ObjectPicker.RowInfo> result = ObjectPickerDialog.Show(true, ModalDialog.PauseMode.PauseSimulator, title,
                EmotionText.Get("PickOk"), EmotionText.Get("PickClose"), tabs, headers, count, new Vector2(-1f, -1f), false, before);
            if (result == null) return null;
            List<object> items = new List<object>();
            foreach (ObjectPicker.RowInfo row in result) if (row != null) items.Add(row.Item);
            return items.Count == 0 ? null : items;
        }
    }

    // Dans le CAS : un bouton a cote des favoris, et la meme entree dans le menu "...".
    // Aucun fichier de l'interface n'est remplace, donc pas de conflit avec les mods qui changent cet ecran.
    public static class CasTastes
    {
        private static CASCharacter sPanel;
        private static Text sPlate, sLabel;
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

        // Appele regulierement par GameMenus.
        public static void Refresh()
        {
            CASCharacter panel = CASCharacter.gSingleton;
            if (panel == null || sFailed) { Forget(); return; }
            try
            {
                if ((object)panel != (object)sPanel) Create(panel);
                bool show = Current() != null;
                if (sPlate != null) sPlate.Visible = show;
                if (sLabel != null) sLabel.Visible = show;
            }
            catch (Exception ex) { sFailed = true; Forget(); Main.Error(ex); } // le menu "..." reste disponible
        }

        // Le jeu detruit nos fenetres avec les siennes.
        public static void Forget() { sPanel = null; sPlate = null; sLabel = null; }

        public static void Reset() { Forget(); sFailed = false; }

        private static void Create(CASCharacter panel)
        {
            Forget();
            Button last = panel.mButtonFavoriteColor;
            WindowBase row = last == null ? null : last.Parent;
            if (row == null) return; // panneau pas encore pret
            sPanel = panel;
            if (!Main.kCasButton) return;
            // A droite du dernier bouton de la ligne des favoris.
            float right = last.Area.BottomRight.x;
            WindowBase random = panel.GetChildByID((uint)CASCharacter.FavoritesControlId.Randomize, true);
            if (random != null && random.Parent == row) right = Math.Max(right, random.Area.BottomRight.x);
            float middle = (last.Area.TopLeft.y + last.Area.BottomRight.y) / 2f;
            sPlate = EmotionHud.Create(row);
            sLabel = EmotionHud.Create(row);
            if (sPlate == null || sLabel == null) return;
            EmotionHud.SetBackground(sPlate, EmotionStyle.Plate(Emotion.Fine, 1));
            EmotionHud.SetBackground(sLabel, "emotionsts3_empty");
            sPlate.Caption = "";
            sPlate.IgnoreMouse = false;
            sPlate.TooltipText = EmotionText.Get("CasTip");
            sPlate.MouseUp += new UIEventHandler<UIMouseEventArgs>(OnClick);
            sLabel.TextColor = new Color(0xFF1C2C55);
            sLabel.Caption = EmotionText.Get("CasButton");
            sLabel.Area = EmotionHud.Box(0f, 0f, 180f, 10f);
            sLabel.AutoSize(false);
            sLabel.AutoSize(true);
            Rect box = sLabel.Area;
            float width = box.Width + 24f, height = 30f;
            float x = (float)Math.Round(right + 8f + Main.kCasButtonOffsetX), y = (float)Math.Round(middle - height / 2f + Main.kCasButtonOffsetY);
            sPlate.Area = EmotionHud.Box(x, y, width, height);
            sLabel.Area = EmotionHud.Box((float)Math.Round(x + 12f), (float)Math.Round(y + (height - box.Height) / 2f), box.Width, box.Height);
            for (WindowBase w = row; w != null; w = w.Parent)
            {
                w.Clip = false; // il peut depasser du cadre
                if (w == panel) break;
            }
            sPlate.MoveToFront();
            sLabel.MoveToFront();
        }

        private static void OnClick(WindowBase sender, UIMouseEventArgs args)
        {
            try
            {
                if (args.MouseKey != MouseKeys.kMouseLeft) return;
                args.Handled = true;
                TasteWindow.Open(Current());
            }
            catch (Exception ex) { Main.Error(ex); }
        }
    }
}
