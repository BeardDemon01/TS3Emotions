using System;
using System.Collections.Generic;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Une animation declaree par un autre mod, pour une ou plusieurs emotions.
    public class CustomAnimation
    {
        public string Clip;     // a_..._x : ados et plus ; c_..._x : enfants, dont le squelette est different
        public bool ForChild;
        public bool Female = true, Male = true;
        public readonly List<Emotion> Emotions = new List<Emotion>();
    }

    // Lit les animations d'autres mods : balises <CustomAnimation> de leur fichier XML.
    // Rien n'en est garde dans les sauvegardes.
    public static class CustomAnimations
    {
        private static readonly List<CustomAnimation> sAll = new List<CustomAnimation>();

        public static int Count { get { return sAll.Count; } }
        public static void Clear() { sAll.Clear(); }

        // Renvoie null, ou ce qui ne va pas (en anglais, pour les moddeurs).
        public static string CheckClip(string clip)
        {
            foreach (char k in clip) if (k != '_' && (k < '0' || k > '9') && (k < 'a' || k > 'z') && (k < 'A' || k > 'Z')) return "letters, digits and underscores only";
            if (!clip.StartsWith("a_") && !clip.StartsWith("c_")) return "the name must start with a_ (teens and older) or c_ (children)";
            return clip.EndsWith("_x") && clip.Length > 4 ? null : "the name must end with _x";
        }

        public static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = EmotionMap.Rows(data, "CustomAnimation");
            if (rows == null) return false;
            foreach (XmlDbRow row in rows.Rows)
            {
                string clip = CustomEmotions.Text(row, "Clip", null);
                if (clip == null) continue;
                if (!CustomSettings.Allows(table, row, "animation " + clip)) continue;
                string problem = CheckClip(clip), gender = CustomEmotions.Text(row, "Gender", null), emotions = CustomEmotions.Text(row, "Emotion", null);
                if (problem == null && Find(clip) != null) problem = "already declared";
                if (problem == null && gender != null && gender != "Female" && gender != "Male") problem = "Gender must be Female, Male or empty";
                CustomAnimation c = new CustomAnimation();
                c.Clip = clip;
                c.ForChild = clip.StartsWith("c_");
                if (gender != null) { c.Female = gender == "Female"; c.Male = !c.Female; }
                if (problem != null) { table.Problem("animation " + clip + " refused: " + problem); continue; }
                // Une emotion inconnue (son mod est absent) n'empeche pas les autres.
                foreach (string part in (emotions == null ? "" : emotions).Split(','))
                {
                    string name = part.Trim();
                    Emotion e;
                    if (name.Length == 0) continue;
                    if (!EmotionMap.TryParseEmotion(name, out e) || e == Emotion.Fine) table.Problem("animation " + clip + ": unknown emotion " + name);
                    else if (c.ForChild && AdultOnly(e)) table.Problem("animation " + clip + ": children never play " + name);
                    else if (!c.Emotions.Contains(e)) c.Emotions.Add(e);
                }
                if (c.Emotions.Count == 0) { table.Problem("animation " + clip + " refused: no usable emotion"); continue; }
                sAll.Add(c);
                // Le jeu ne la trouve pas : elle sera ignoree. Cherche seulement pour le rapport.
                if (Main.kMapReport && !Clips.Exists(clip)) table.Problem("animation " + clip + ": no such clip in the game or in Mods");
            }
            return true;
        }

        private static CustomAnimation Find(string clip)
        {
            return sAll.Find(delegate(CustomAnimation c) { return string.Compare(c.Clip, clip, StringComparison.OrdinalIgnoreCase) == 0; });
        }

        // Comme les actions en solo : voir SoloActs.Allowed.
        private static bool AdultOnly(Emotion e) { return Emotions.IsAdult(e) || Emotions.Base(e) == Emotion.Flirty; }

        // Celles que ce Sim peut jouer maintenant, et que le jeu trouve.
        public static List<string> For(Emotion e, bool child, bool female)
        {
            List<string> found = new List<string>();
            foreach (CustomAnimation c in sAll)
            {
                if (c.ForChild == child && (female ? c.Female : c.Male) && c.Emotions.Contains(e) && Clips.Exists(c.Clip)) found.Add(c.Clip);
            }
            return found;
        }
    }
}
