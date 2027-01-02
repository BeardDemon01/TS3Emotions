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
    // Attirances et orientation : on les choisit dans le CAS, on les voit en jeu. Les listes et le message du jeu ne servent que de secours, si la fenetre a icones ne s'ouvre pas.
    public static class TasteWindow
    {
        private static bool sOpen;

        // Nouveau monde : la tache qui tenait la fenetre n'existe plus.
        public static void Reset() { sOpen = false; }

        public static void Open(SimDescription d)
        {
            if (sOpen || d == null) return;
            sOpen = true;
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { GrowthWindow.Close(); if (!TastePanel.Open(d)) { if (TastePanel.InCas) Run(d); else View(d); } }
                catch (Exception ex) { Main.Error(ex); }
                finally { sOpen = false; }
            }));
        }

        private static void View(SimDescription d)
        {
            SimState s = Tastes.StateOf(d);
            if (s == null) s = Store.Get(d.SimDescriptionId);
            SimpleMessageDialog.Show(EmotionText.Get("PickTitle", d.FirstName), EmotionText.Get("Tastes", Tastes.LikesText(d), Tastes.OffText(d))
                + "\n" + EmotionText.Get("OrientationNow", Orientation.Describe(d, s)) + "\n\n" + EmotionText.Get("PickReadOnly"));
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
                if (!BetterCas.Present) rows.Add(Row(2, EmotionText.Get("PickAttracted"), EmotionText.Get("Attracted" + s.Attracted)));
                if (!BetterCas.Present && !Tastes.Young(d)) rows.Add(Row(3, EmotionText.Get("PickLove"), EmotionText.Get("Love" + s.LoveStyle)));
                rows.Add(Row(4, EmotionText.Get("PickRandom"), ""));
                string seen = d.CreatedSim == null || Tastes.Young(d) ? "" : Tastes.LookText(d.CreatedSim);
                if (seen.Length > 0) rows.Add(Row(5, EmotionText.Get("PickLook"), seen));
                List<object> picked = Ask(EmotionText.Get("PickTitle", d.FirstName), rows, 1, null, "PickSetting", "PickNow");
                if (picked == null) break;
                switch ((int)picked[0])
                {
                    case 0: PickTastes(d, true); break;
                    case 1: PickTastes(d, false); break;
                    case 2: PickAttracted(d, s); break;
                    case 3: PickLove(d, s); break;
                    case 4: Tastes.Shuffle(d); break;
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
            int from = likes ? 0 : TasteRules.Likes, to = likes ? TasteRules.Likes : TasteRules.Slots;
            List<object> picked = AskTastes(EmotionText.Get(likes ? "AskLikes" : "AskOff", d.FirstName), to - from, Tastes.Of(d), from, to, Tastes.Young(d));
            if (picked == null) return;
            picked.RemoveAll(delegate(object o) { return (int)o < 0; });
            for (int i = from; i < to; i++) Tastes.Choose(d, i, -1);
            for (int i = from; i < to && i - from < picked.Count; i++) Tastes.Choose(d, i, (int)picked[i - from]);
        }

        private static List<object> AskTastes(string title, int count, int[] now, int from, int to, bool teen)
        {
            List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>(), before = new List<ObjectPicker.RowInfo>();
            rows.Add(Row(-1, Tastes.Name(-1), ""));
            foreach (bool look in new bool[] { true, false })
                for (int i = 0; i < TasteRules.Count; i++)
                {
                    if (TasteRules.IsLook(i) != look || teen && !TasteRules.ForTeen(i)) continue;
                    ObjectPicker.RowInfo row = Row(i, Tastes.Name(i), EmotionText.Get(look ? "GroupLook" : "GroupInside"));
                    rows.Add(row);
                    for (int k = from; k < to; k++) if (now[k] == i) before.Add(row);
                }
            foreach (CustomTaste c in CustomTastes.All)
            {
                if (teen && !CustomTastes.ForTeen(c.Id)) continue;
                ObjectPicker.RowInfo row = Row(c.Id, c.Name, c.Group == TasteRules.OtherGroup ? c.Title : EmotionText.Get("Group" + c.Group));
                rows.Add(row);
                for (int k = from; k < to; k++) if (now[k] == c.Id) before.Add(row);
            }
            if (before.Count == 0) before.Add(rows[0]);
            return Ask(title, rows, count, before, "PickTaste", "PickGroup");
        }

        private static void PickAttracted(SimDescription d, SimState s)
        {
            object picked = PickOne("PickAttracted", Tastes.Young(d) ? "TeenAttracted" : "Attracted", 5, s.Attracted);
            if (picked != null) Orientation.Choose(d, s, (Attracted)(int)picked);
        }

        private static void PickLove(SimDescription d, SimState s)
        {
            object picked = PickOne("PickLove", "Love", 3, s.LoveStyle);
            if (picked != null) { s.LoveStyle = (int)picked; s.TastesRead = true; }
        }

        private static object PickOne(string title, string key, int count, int now)
        {
            List<ObjectPicker.RowInfo> rows = new List<ObjectPicker.RowInfo>(), before = new List<ObjectPicker.RowInfo>();
            for (int i = 0; i < count; i++) rows.Add(Row(i, EmotionText.Get(key + i), key == "TeenAttracted" ? "" : EmotionText.Get(key + "Tip" + i)));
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
            headers.Add(new ObjectPicker.HeaderInfo(EmotionText.Prefix + left, EmotionText.Prefix + left, (int)UiScale.Px(260f)));
            headers.Add(new ObjectPicker.HeaderInfo(EmotionText.Prefix + right, EmotionText.Prefix + right, (int)UiScale.Px(330f)));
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
}
