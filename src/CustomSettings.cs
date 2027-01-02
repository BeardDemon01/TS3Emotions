using System;
using System.Collections.Generic;
using System.Globalization;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    public enum SettingType { Check, Choice, Number }

    // Un reglage declare par un autre mod, montre dans la fenetre d'EmotionsTS3 (OptionsWindow).
    public class CustomSetting
    {
        public string Key, Mod, ModName, Name, Info;    // Mod range les reglages ; ModName est son nom dans la langue du jeu
        public SettingType Type;
        public string Default;
        public string[] Choices, ChoiceNames;
        public float Min, Max, Step;

        // La valeur telle qu'on la garde, ou null si elle n'est pas permise.
        public string Clean(string value)
        {
            if (value == null) return null;
            value = value.Trim();
            if (Type == SettingType.Check)
            {
                string low = value.ToLowerInvariant();
                return low == "true" || low == "false" ? low : null;
            }
            if (Type == SettingType.Choice)
            {
                foreach (string choice in Choices) if (string.Compare(choice, value, StringComparison.OrdinalIgnoreCase) == 0) return choice;
                return null;
            }
            float number;
            return CustomSettings.TryNumber(value, out number) && number >= Min - 0.0001f && number <= Max + 0.0001f ? CustomSettings.Write(number) : null;
        }

        // Un cran de plus ou de moins, sans sortir des bornes.
        public string Move(string value, int steps)
        {
            float number;
            if (!CustomSettings.TryNumber(value, out number)) number = Min;
            return CustomSettings.Write(Math.Max(Min, Math.Min(Max, number + steps * Step)));
        }
    }

    // Lit les reglages d'autres mods : balises <CustomSetting> de leur fichier XML.
    // Seules les valeurs differentes de celles d'origine sont gardees dans la sauvegarde (Store.sSettings).
    public static class CustomSettings
    {
        public const int kMaxPerMod = 60, kMaxChoices = 8;

        private static readonly List<CustomSetting> sAll = new List<CustomSetting>();
        private static bool sRead;  // les declarations ont ete lues
        private static bool sUsed;  // une balise <If> depend d'un reglage

        public static int Count { get { return sAll.Count; } }
        public static void Clear() { sAll.Clear(); sUsed = false; }
        public static void Done() { sRead = true; }

        // Un autre mod peut demander une valeur avant que le notre ait lu les fichiers.
        public static void Ensure() { if (!sRead) EmotionMap.ReadSettings(); }

        public static CustomSetting Find(string key)
        {
            return key == null ? null : sAll.Find(delegate(CustomSetting c) { return string.Compare(c.Key, key, StringComparison.OrdinalIgnoreCase) == 0; });
        }

        public static bool TryNumber(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static string Write(float value)
        {
            value = (float)Math.Round(value, 3);
            return (value == 0f ? 0f : value).ToString("0.###", CultureInfo.InvariantCulture); // jamais "-0"
        }

        // ----- Lecture -----

        public static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = EmotionMap.Rows(data, "CustomSetting");
            if (rows == null) return false;
            string locale = StringTable.GetLocale();
            foreach (XmlDbRow row in rows.Rows)
            {
                string key = row.GetString("Key");
                if (string.IsNullOrEmpty(key)) continue;
                CustomSetting c = new CustomSetting();
                c.Key = key;
                c.Mod = CustomEmotions.Text(row, "Mod", null);
                c.ModName = CustomEmotions.Text(row, "Mod", locale);
                c.Name = CustomEmotions.Text(row, "Name", locale);
                c.Info = CustomEmotions.Text(row, "Info", locale);
                string problem = Emotions.CheckKey(key);
                if (problem == null && Find(key) != null) problem = "already defined";
                if (problem == null && c.Mod == null) problem = "Mod is missing";
                if (problem == null && c.Name == null) problem = "Name is missing";
                if (problem == null && OfMod(c.Mod).Count >= kMaxPerMod) problem = "too many settings for this mod, " + kMaxPerMod + " at most";
                if (problem == null) problem = ReadType(c, row, locale);
                if (problem != null) { table.Problem("setting " + key + " refused: " + problem); continue; }
                sAll.Add(c);
            }
            return true;
        }

        private static string ReadType(CustomSetting c, XmlDbRow row, string locale)
        {
            string type = CustomEmotions.Text(row, "Type", null), normal = CustomEmotions.Text(row, "Default", null);
            if (type == null || type == "Check") { c.Type = SettingType.Check; c.Default = "false"; }
            else if (type == "Choice")
            {
                c.Type = SettingType.Choice;
                c.Choices = Split(CustomEmotions.Text(row, "Choices", null));
                c.ChoiceNames = Split(CustomEmotions.Text(row, "ChoiceNames", locale));
                if (c.Choices.Length < 2 || c.Choices.Length > kMaxChoices) return "Choices must list 2 to " + kMaxChoices + " values, separated by |";
                for (int i = 0; i < c.Choices.Length; i++)
                {
                    if (c.Choices[i].Length == 0) return "a value of Choices is empty";
                    for (int k = 0; k < i; k++) if (string.Compare(c.Choices[i], c.Choices[k], StringComparison.OrdinalIgnoreCase) == 0) return "Choices lists " + c.Choices[i] + " twice";
                }
                if (c.ChoiceNames.Length == 0) c.ChoiceNames = c.Choices;
                if (c.ChoiceNames.Length != c.Choices.Length) return "ChoiceNames and Choices must have the same length";
                c.Default = c.Choices[0];
            }
            else if (type == "Number")
            {
                c.Type = SettingType.Number;
                string step = CustomEmotions.Text(row, "Step", null);
                if (!TryNumber(CustomEmotions.Text(row, "Min", null), out c.Min) || !TryNumber(CustomEmotions.Text(row, "Max", null), out c.Max) || c.Min >= c.Max) return "Min and Max must be numbers, Min below Max";
                if (Math.Max(Math.Abs(c.Min), Math.Abs(c.Max)) > 100000f) return "Min and Max must stay within 100000";
                c.Step = 1f;
                if (step != null && !TryNumber(step, out c.Step) || c.Step < 0.001f) return "Step must be a number, 0.001 or more";
                c.Default = Write(c.Min);
            }
            else return "Type must be Check, Choice or Number";
            if (normal == null) return null;
            c.Default = c.Clean(normal);
            return c.Default == null ? "Default is not an allowed value" : null;
        }

        private static string[] Split(string text)
        {
            if (text == null) return new string[0];
            string[] parts = text.Split('|');
            for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();
            return parts;
        }

        // Balise <If> d'une autre ligne : "Cle" (case cochee) ou "Cle=Valeur". Vide : toujours vrai.
        public static bool Allows(EmotionTable table, XmlDbRow row, string what)
        {
            string text = CustomEmotions.Text(row, "If", null);
            if (text == null) return true;
            int at = text.IndexOf('=');
            string key = (at < 0 ? text : text.Substring(0, at)).Trim();
            CustomSetting c = Find(key);
            if (c == null) { table.Problem(what + ": unknown setting " + key); return false; }
            string wanted = c.Clean(at < 0 ? "true" : text.Substring(at + 1));
            if (wanted == null) { table.Problem(what + ": " + text + " is not an allowed value of this setting"); return false; }
            sUsed = true;
            return ValueOf(c) == wanted;
        }

        // ----- Valeurs -----

        public static string ValueOf(CustomSetting c)
        {
            string value = null;
            // Le mod a pu changer depuis la sauvegarde : une valeur qui n'est plus permise redevient celle d'origine.
            if (Store.sSettings != null && Store.sSettings.TryGetValue(c.Key.ToLowerInvariant(), out value)) value = c.Clean(value);
            return value == null ? c.Default : value;
        }

        // Faux si cette valeur n'est pas permise.
        public static bool Set(CustomSetting c, string value)
        {
            string clean = c.Clean(value);
            if (clean == null) return false;
            Dictionary<CustomSetting, string> one = new Dictionary<CustomSetting, string>();
            one[c] = clean;
            Apply(one);
            return true;
        }

        // Tout est ecrit avant que les autres mods soient prevenus : ils voient l'ensemble des nouveaux choix.
        public static void Apply(Dictionary<CustomSetting, string> choices)
        {
            List<CustomSetting> changed = new List<CustomSetting>();
            foreach (KeyValuePair<CustomSetting, string> pair in choices)
            {
                string value = pair.Key.Clean(pair.Value), id = pair.Key.Key.ToLowerInvariant();
                if (value == null || value == ValueOf(pair.Key)) continue;
                if (Store.sSettings == null) Store.sSettings = new Dictionary<string, string>();
                if (value == pair.Key.Default) Store.sSettings.Remove(id); else Store.sSettings[id] = value;
                changed.Add(pair.Key);
            }
            Announce(changed);
        }

        // Ceux que le joueur a changes.
        public static List<CustomSetting> Changed() { return sAll.FindAll(delegate(CustomSetting c) { return ValueOf(c) != c.Default; }); }

        public static void Announce(List<CustomSetting> changed)
        {
            if (changed.Count == 0) return;
            Refresh();
            foreach (CustomSetting c in changed) SettingApi.Tell(c.Key, ValueOf(c));
        }

        // Les valeurs ont change : relire les lignes qui en dependent.
        public static void Refresh()
        {
            try { if (sUsed) { EmotionMap.Load(false); Intimacy.Reset(); } }
            catch (Exception ex) { Log.Error(ex); }
        }

        // ----- Fenetre : un groupe par mod, dans l'ordre alphabetique -----

        public static List<string> Mods()
        {
            List<string> mods = new List<string>();
            foreach (CustomSetting c in sAll) if (!mods.Contains(c.Mod)) mods.Add(c.Mod);
            mods.Sort(delegate(string a, string b) { return string.Compare(a, b, StringComparison.OrdinalIgnoreCase); });
            return mods;
        }

        public static List<CustomSetting> OfMod(string mod) { return sAll.FindAll(delegate(CustomSetting c) { return c.Mod == mod; }); }
    }

    // Pour les mods de script, par reflexion. Contrat public : ne plus changer ces methodes.
    public static class SettingApi
    {
        private static readonly List<Action<object[]>> sListeners = new List<Action<object[]>>();
        private static int sDepth;

        // "true" ou "false", un des Choices, ou un nombre avec un point. null si ce reglage n'existe pas.
        public static string Get(string key)
        {
            CustomSettings.Ensure();
            CustomSetting c = CustomSettings.Find(key);
            return c == null ? null : CustomSettings.ValueOf(c);
        }

        public static bool IsOn(string key) { return Get(key) == "true"; }

        // 0 si ce n'est pas un nombre.
        public static float Number(string key)
        {
            float value;
            return CustomSettings.TryNumber(Get(key), out value) ? value : 0f;
        }

        // Faux si le reglage n'existe pas, ou si la valeur n'est pas permise.
        public static bool Set(string key, string value)
        {
            CustomSettings.Ensure();
            CustomSetting c = CustomSettings.Find(key);
            return c != null && CustomSettings.Set(c, value);
        }

        // heard recoit chaque changement : { nom du reglage, nouvelle valeur }.
        public static void Listen(Action<object[]> heard)
        {
            if (heard != null && !sListeners.Contains(heard)) sListeners.Add(heard);
        }

        internal static void Tell(string key, string value)
        {
            if (sDepth >= 8) return; // deux mods qui se repondent sans fin
            sDepth++;
            try
            {
                foreach (Action<object[]> heard in sListeners.ToArray())
                {
                    try { heard(new object[] { key, value }); }
                    catch (Exception ex) { Log.Error(ex); } // la panne d'un autre mod ne doit rien bloquer ici
                }
            }
            finally { sDepth--; }
        }
    }
}
